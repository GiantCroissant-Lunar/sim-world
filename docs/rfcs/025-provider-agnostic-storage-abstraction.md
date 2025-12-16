# RFC-025: Provider-Agnostic Storage Abstraction

## Status: Draft

## Author: (Architecture Review)

## Created: 2025-12-16

## Depends On: RFC-001, RFC-002, RFC-009, RFC-021

---

## 1. Overview

This RFC addresses critical architectural flaws in the current `IDocumentStore` abstraction that leak ArangoDB implementation details and force non-ArangoDB providers to implement complex, inefficient AQL parsers.

**Problem**: The current `IDocumentStore` interface specifies "AQL filter expression" in its contract, forcing implementations like LiteDB to:

- Parse AQL-like string filters using complex regex (639 lines)
- Load entire collections into memory for filtering
- Abandon native query capabilities
- Duplicate logic for different data representations
- Suffer poor performance and maintainability

**Solution**: Redesign storage abstractions to:

- Remove database-specific concepts from interfaces
- Allow providers to use native query capabilities
- Support both simple predicates and complex specifications
- Enable performance optimizations per provider
- Maintain type safety and compile-time checking

---

## 2. Current Architecture Problems

### 2.1 Interface Pollution

**Current `IDocumentStore.cs` (lines 19-26):**

```csharp
/// <summary>
/// Query documents from a collection with an optional filter.
/// </summary>
/// <typeparam name="T">Document type.</typeparam>
/// <param name="collection">Collection name.</param>
/// <param name="filter">Optional AQL filter expression (uses 'doc' as the document variable).</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>Async enumerable of matching documents.</returns>
IAsyncEnumerable<T> QueryAsync<T>(string collection, string? filter = null, CancellationToken ct = default) where T : class;
```

**Issues:**

1. **Leaks ArangoDB concepts**: "AQL filter expression" is provider-specific
2. **String-based queries**: No type safety or compile-time validation
3. **Forces emulation**: Non-ArangoDB providers must parse AQL
4. **No optimization**: Can't leverage native database capabilities

### 2.2 Complex Filter Compiler

**LiteDbFilterCompiler.cs complexity:**

- **639 lines** of regex-based parsing
- **7 different regex patterns** for various filter types
- **Duplicated logic**: `Compile<T>()` and `CompileBson()` do the same work
- **Reflection overhead**: Heavy property access via reflection
- **No caching**: Predicates recompiled on every query
- **Limited extensibility**: New filter patterns require regex updates

**Example patterns it attempts to parse:**

```
doc.Prop == 'value'
doc.Prop != 'value'
doc.Prop >= 123
'value' IN doc.SomeList
HAS(doc.Languages, 'languageId')
doc.Status == 'Active' OR doc.Status == 'Rebuilding'
```

### 2.3 Performance Anti-Patterns

**Global locking in LiteDbDocumentStore:**

```csharp
private readonly object _lock = new();

public Task<T?> GetAsync<T>(...)
{
    lock (_lock)  // Serializes ALL operations
    {
        // ...
    }
}
```

**In-memory filtering:**

```csharp
public async IAsyncEnumerable<T> QueryAsync<T>(string collection, string? filter, ...)
{
    List<BsonDocument> docs;
    lock (_lock)
    {
        docs = GetCollection(collection).FindAll().ToList();  // Load ENTIRE collection
    }

    var predicate = LiteDbFilterCompiler.Compile<T>(filter);  // Parse filter string

    foreach (var doc in docs)  // Filter in-memory
    {
        if (predicate(entity))
            yield return entity;
    }
}
```

**Problems:**

- Loads entire collections into memory
- No database indexing utilized
- Memory usage grows linearly with data
- No pagination support
- Synchronous operations disguised as async

### 2.4 Real-World Impact

**From `ArangoSettlementReader.cs` usage:**

```csharp
public async IAsyncEnumerable<SettlementModel> GetActiveAsync(...)
{
    var filter = "doc.Status == 'Active' OR doc.Status == 'Rebuilding'";
    await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct))
    {
        yield return settlement;
    }
}
```

**With LiteDB implementation:**

1. Load all settlements into memory (could be thousands)
2. Parse filter string with regex
3. Evaluate predicate for each settlement
4. Cannot use LiteDB index on `Status` field
5. No way to optimize OR conditions

---

## 3. Proposed Architecture

### 3.1 Core Design Principles

1. **Provider Agnostic**: No database-specific concepts in abstractions
2. **Type Safe**: Compile-time checking, no string-based queries
3. **Performance**: Allow native query optimization
4. **Flexible**: Support simple predicates and complex specifications
5. **Maintainable**: Clear separation of concerns

### 3.2 Three-Tier Query Strategy

```
┌─────────────────────────────────────────────────────────────────┐
│                  Tier 1: Simple Predicates                       │
│              (Expression<Func<T, bool>>)                         │
│  • Type-safe LINQ expressions                                    │
│  • Each provider translates to native queries                    │
│  • Best for single conditions                                    │
└─────────────────────────────────────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│              Tier 2: Specifications (Rich Queries)               │
│                 (ISpecification<T>)                              │
│  • Complex multi-condition queries                               │
│  • Composable with AND/OR/NOT                                    │
│  • Each provider optimizes to native queries                     │
└─────────────────────────────────────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│         Tier 3: Provider-Specific Queries (Escape Hatch)         │
│            (IProviderQuery / Raw Query Support)                  │
│  • AQL for ArangoDB                                              │
│  • BsonExpression for LiteDB                                     │
│  • SQL for relational databases                                  │
└─────────────────────────────────────────────────────────────────┘
```

### 3.3 New Interface Design

#### 3.3.1 Core Document Store

```csharp
namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Generic document storage interface for materialized entities.
/// Provides type-safe querying without leaking provider implementation details.
/// </summary>
public interface IDocumentStore
{
    /// <summary>
    /// Get a document by collection and ID.
    /// </summary>
    Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default)
        where T : class;

    /// <summary>
    /// Query documents with a type-safe predicate.
    /// Providers translate expressions to native queries (AQL, BsonExpression, SQL, etc.).
    /// </summary>
    /// <param name="collection">Collection name.</param>
    /// <param name="predicate">Optional LINQ predicate for filtering.</param>
    /// <param name="options">Query options (ordering, pagination, etc.).</param>
    IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        QueryOptions? options = null,
        CancellationToken ct = default)
        where T : class;

    /// <summary>
    /// Query documents using a specification.
    /// Specifications can express complex queries that providers optimize.
    /// </summary>
    IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        ISpecification<T> specification,
        QueryOptions? options = null,
        CancellationToken ct = default)
        where T : class;

    /// <summary>
    /// Insert or update a document.
    /// </summary>
    Task UpsertAsync<T>(string collection, string id, T document, CancellationToken ct = default)
        where T : class;

    /// <summary>
    /// Delete a document by ID.
    /// </summary>
    Task<bool> DeleteAsync(string collection, string id, CancellationToken ct = default);

    /// <summary>
    /// Count documents matching a predicate.
    /// </summary>
    Task<int> CountAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        CancellationToken ct = default)
        where T : class;

    /// <summary>
    /// Count documents matching a specification.
    /// </summary>
    Task<int> CountAsync<T>(
        string collection,
        ISpecification<T> specification,
        CancellationToken ct = default)
        where T : class;

    /// <summary>
    /// Check if a document exists.
    /// </summary>
    Task<bool> ExistsAsync(string collection, string id, CancellationToken ct = default);

    /// <summary>
    /// Bulk insert documents.
    /// </summary>
    Task BulkInsertAsync<T>(
        string collection,
        IEnumerable<KeyValuePair<string, T>> documents,
        CancellationToken ct = default)
        where T : class;
}

/// <summary>
/// Query options for pagination, sorting, etc.
/// </summary>
public sealed record QueryOptions
{
    /// <summary>
    /// Maximum number of results to return.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Number of results to skip.
    /// </summary>
    public int? Offset { get; init; }

    /// <summary>
    /// Sort expressions.
    /// </summary>
    public IReadOnlyList<SortExpression>? SortBy { get; init; }
}

public sealed record SortExpression
{
    public required string PropertyName { get; init; }
    public SortDirection Direction { get; init; } = SortDirection.Ascending;
}

public enum SortDirection
{
    Ascending,
    Descending
}
```

#### 3.3.2 Specification Pattern

```csharp
namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Represents a query specification that can be satisfied by entities.
/// Providers can optimize specifications to native queries.
/// </summary>
public interface ISpecification<T>
{
    /// <summary>
    /// In-memory predicate for specification satisfaction.
    /// Used for fallback filtering or testing.
    /// </summary>
    Func<T, bool> IsSatisfiedBy { get; }

    /// <summary>
    /// Convert this specification to a provider-specific query.
    /// Returns null if the provider doesn't support optimization.
    /// </summary>
    object? ToProviderQuery(IQueryCompiler compiler);
}

/// <summary>
/// Provider-specific query compiler.
/// Each storage provider implements this to translate specifications to native queries.
/// </summary>
public interface IQueryCompiler
{
    /// <summary>
    /// Provider identifier (e.g., "ArangoDB", "LiteDB", "InMemory").
    /// </summary>
    string ProviderId { get; }

    /// <summary>
    /// Compile an expression to a provider-specific query.
    /// </summary>
    object? CompileExpression<T>(Expression<Func<T, bool>> expression);

    /// <summary>
    /// Compile a specification to a provider-specific query.
    /// </summary>
    object? CompileSpecification<T>(ISpecification<T> specification);
}
```

#### 3.3.3 Common Specifications

```csharp
namespace SimWorld.Abstractions.Storage.Specifications;

/// <summary>
/// Base class for common specifications.
/// </summary>
public abstract class Specification<T> : ISpecification<T>
{
    public abstract Func<T, bool> IsSatisfiedBy { get; }

    public virtual object? ToProviderQuery(IQueryCompiler compiler)
    {
        // Default: no optimization
        return null;
    }

    public static ISpecification<T> operator &(Specification<T> left, Specification<T> right)
        => new AndSpecification<T>(left, right);

    public static ISpecification<T> operator |(Specification<T> left, Specification<T> right)
        => new OrSpecification<T>(left, right);

    public static ISpecification<T> operator !(Specification<T> spec)
        => new NotSpecification<T>(spec);
}

/// <summary>
/// Specification that wraps a LINQ expression.
/// </summary>
public sealed class ExpressionSpecification<T> : Specification<T>
{
    private readonly Expression<Func<T, bool>> _expression;
    private readonly Func<T, bool> _compiled;

    public ExpressionSpecification(Expression<Func<T, bool>> expression)
    {
        _expression = expression ?? throw new ArgumentNullException(nameof(expression));
        _compiled = expression.Compile();
    }

    public override Func<T, bool> IsSatisfiedBy => _compiled;

    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileExpression(_expression);
}

/// <summary>
/// Combines specifications with AND logic.
/// </summary>
public sealed class AndSpecification<T> : Specification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    public AndSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left ?? throw new ArgumentNullException(nameof(left));
        _right = right ?? throw new ArgumentNullException(nameof(right));
    }

    public override Func<T, bool> IsSatisfiedBy =>
        entity => _left.IsSatisfiedBy(entity) && _right.IsSatisfiedBy(entity);

    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileSpecification(this);
}

/// <summary>
/// Combines specifications with OR logic.
/// </summary>
public sealed class OrSpecification<T> : Specification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    public OrSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left ?? throw new ArgumentNullException(nameof(left));
        _right = right ?? throw new ArgumentNullException(nameof(right));
    }

    public override Func<T, bool> IsSatisfiedBy =>
        entity => _left.IsSatisfiedBy(entity) || _right.IsSatisfiedBy(entity);

    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileSpecification(this);
}

/// <summary>
/// Negates a specification.
/// </summary>
public sealed class NotSpecification<T> : Specification<T>
{
    private readonly ISpecification<T> _spec;

    public NotSpecification(ISpecification<T> spec)
    {
        _spec = spec ?? throw new ArgumentNullException(nameof(spec));
    }

    public override Func<T, bool> IsSatisfiedBy =>
        entity => !_spec.IsSatisfiedBy(entity);

    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileSpecification(this);
}

/// <summary>
/// Specification for property equality.
/// </summary>
public sealed class PropertyEqualsSpecification<T, TValue> : Specification<T>
{
    private readonly Expression<Func<T, TValue>> _propertySelector;
    private readonly TValue _value;
    private readonly Func<T, TValue> _compiledSelector;

    public PropertyEqualsSpecification(Expression<Func<T, TValue>> propertySelector, TValue value)
    {
        _propertySelector = propertySelector ?? throw new ArgumentNullException(nameof(propertySelector));
        _value = value;
        _compiledSelector = propertySelector.Compile();
    }

    public override Func<T, bool> IsSatisfiedBy =>
        entity => EqualityComparer<TValue>.Default.Equals(_compiledSelector(entity), _value);

    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        // Build expression: entity => propertySelector(entity) == value
        var parameter = _propertySelector.Parameters[0];
        var body = Expression.Equal(_propertySelector.Body, Expression.Constant(_value));
        var lambda = Expression.Lambda<Func<T, bool>>(body, parameter);

        return compiler.CompileExpression(lambda);
    }
}

/// <summary>
/// Specification for collection containment.
/// </summary>
public sealed class ContainsSpecification<T, TItem> : Specification<T>
{
    private readonly Expression<Func<T, IEnumerable<TItem>>> _collectionSelector;
    private readonly TItem _item;
    private readonly Func<T, IEnumerable<TItem>> _compiledSelector;

    public ContainsSpecification(Expression<Func<T, IEnumerable<TItem>>> collectionSelector, TItem item)
    {
        _collectionSelector = collectionSelector ?? throw new ArgumentNullException(nameof(collectionSelector));
        _item = item;
        _compiledSelector = collectionSelector.Compile();
    }

    public override Func<T, bool> IsSatisfiedBy =>
        entity => _compiledSelector(entity)?.Contains(_item) ?? false;

    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        // This is provider-specific and may need custom handling
        return compiler.CompileSpecification(this);
    }
}
```

#### 3.3.4 Provider-Specific Extension (Escape Hatch)

```csharp
namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Extension interface for providers that support raw queries.
/// This is an "escape hatch" for provider-specific optimizations.
/// </summary>
public interface IProviderQuerySupport
{
    /// <summary>
    /// Provider identifier.
    /// </summary>
    string ProviderId { get; }

    /// <summary>
    /// Execute a provider-specific query.
    /// </summary>
    /// <param name="collection">Collection name.</param>
    /// <param name="providerQuery">Provider-specific query object.</param>
    /// <param name="options">Query options.</param>
    IAsyncEnumerable<T> QueryWithProviderAsync<T>(
        string collection,
        object providerQuery,
        QueryOptions? options = null,
        CancellationToken ct = default)
        where T : class;
}

/// <summary>
/// Extension methods for provider-specific queries.
/// </summary>
public static class ProviderQueryExtensions
{
    /// <summary>
    /// Execute an ArangoDB AQL query (if provider supports it).
    /// </summary>
    public static IAsyncEnumerable<T> QueryAqlAsync<T>(
        this IDocumentStore store,
        string collection,
        string aqlFilter,
        QueryOptions? options = null,
        CancellationToken ct = default)
        where T : class
    {
        if (store is not IProviderQuerySupport provider || provider.ProviderId != "ArangoDB")
        {
            throw new NotSupportedException($"AQL queries are only supported by ArangoDB provider.");
        }

        return provider.QueryWithProviderAsync<T>(collection, new AqlQuery(aqlFilter), options, ct);
    }

    /// <summary>
    /// Execute a LiteDB BsonExpression query (if provider supports it).
    /// </summary>
    public static IAsyncEnumerable<T> QueryBsonAsync<T>(
        this IDocumentStore store,
        string collection,
        string bsonExpression,
        QueryOptions? options = null,
        CancellationToken ct = default)
        where T : class
    {
        if (store is not IProviderQuerySupport provider || provider.ProviderId != "LiteDB")
        {
            throw new NotSupportedException($"BsonExpression queries are only supported by LiteDB provider.");
        }

        return provider.QueryWithProviderAsync<T>(collection, new BsonQuery(bsonExpression), options, ct);
    }
}

// Provider-specific query types
public sealed record AqlQuery(string Filter);
public sealed record BsonQuery(string Expression);
```

---

## 4. Provider Implementations

### 4.1 ArangoDB Implementation

```csharp
namespace SimWorld.Storage.Documents.ArangoDB;

public sealed class ArangoDocumentStore : IDocumentStore, IProviderQuerySupport
{
    private readonly ArangoDbContext _context;
    private readonly ArangoQueryCompiler _compiler;

    public string ProviderId => "ArangoDB";

    public ArangoDocumentStore(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _compiler = new ArangoQueryCompiler();
    }

    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        using var db = _context.CreateDatabase();
        var query = db.Query<T>();

        if (predicate is not null)
        {
            // ArangoDB.Client supports LINQ expressions directly
            query = query.Where(predicate);
        }

        if (options?.SortBy is not null)
        {
            foreach (var sort in options.SortBy)
            {
                query = sort.Direction == SortDirection.Ascending
                    ? query.OrderBy(sort.PropertyName)
                    : query.OrderByDescending(sort.PropertyName);
            }
        }

        if (options?.Offset is not null)
        {
            query = query.Skip(options.Offset.Value);
        }

        if (options?.Limit is not null)
        {
            query = query.Take(options.Limit.Value);
        }

        await foreach (var item in query.AsAsyncEnumerable().WithCancellation(ct))
        {
            yield return item;
        }
    }

    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        ISpecification<T> specification,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        // Try to compile specification to AQL
        var compiled = specification.ToProviderQuery(_compiler);

        if (compiled is Expression<Func<T, bool>> expression)
        {
            // Use compiled expression
            await foreach (var item in QueryAsync(collection, expression, options, ct))
            {
                yield return item;
            }
        }
        else
        {
            // Fallback: filter in-memory
            await foreach (var item in QueryAsync<T>(collection, null, options, ct))
            {
                if (specification.IsSatisfiedBy(item))
                {
                    yield return item;
                }
            }
        }
    }

    public async IAsyncEnumerable<T> QueryWithProviderAsync<T>(
        string collection,
        object providerQuery,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        if (providerQuery is AqlQuery aql)
        {
            using var db = _context.CreateDatabase();
            var query = db.Query<T>();

            // Apply raw AQL filter
            // This would require ArangoDB.Client support for raw AQL injection
            // Or build the query using their API

            // For now, this is a placeholder showing the pattern
            throw new NotImplementedException("Raw AQL support pending");
        }

        throw new ArgumentException($"Unsupported provider query type: {providerQuery?.GetType().Name}");
    }

    // Other methods: GetAsync, UpsertAsync, etc. (implementation omitted for brevity)
}

/// <summary>
/// Compiles specifications and expressions to ArangoDB queries.
/// </summary>
public sealed class ArangoQueryCompiler : IQueryCompiler
{
    public string ProviderId => "ArangoDB";

    public object? CompileExpression<T>(Expression<Func<T, bool>> expression)
    {
        // ArangoDB.Client supports LINQ expressions directly
        return expression;
    }

    public object? CompileSpecification<T>(ISpecification<T> specification)
    {
        // For AND/OR/NOT specifications, we can compose expressions
        if (specification is AndSpecification<T> and)
        {
            // Recursively compile sub-specifications and combine
            // Implementation details omitted
        }

        // For custom specifications, providers may need specific handling
        return null;
    }
}
```

### 4.2 LiteDB Implementation

```csharp
namespace SimWorld.Storage.Documents.LiteDB;

public sealed class LiteDbDocumentStore : IDocumentStore, IProviderQuerySupport, IDisposable
{
    private readonly LiteDatabase _database;
    private readonly BsonMapper _mapper;
    private readonly LiteDbQueryCompiler _compiler;
    private readonly ReaderWriterLockSlim _lock = new();
    private bool _disposed;

    public string ProviderId => "LiteDB";

    public LiteDbDocumentStore(LiteDbDocumentStoreOptions options)
    {
        var connectionString = string.IsNullOrWhiteSpace(options.ConnectionString)
            ? "Filename=simworld-documents.db;Connection=shared"
            : options.ConnectionString;

        _mapper = new BsonMapper { EnumAsInteger = false };
        _database = new LiteDatabase(connectionString, _mapper);
        _compiler = new LiteDbQueryCompiler();
    }

    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        IEnumerable<BsonDocument> query;

        _lock.EnterReadLock();
        try
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            if (predicate is not null)
            {
                // Compile expression to BsonExpression (LiteDB's native query)
                var bsonExpression = _compiler.CompileExpression(predicate);

                if (bsonExpression is not null)
                {
                    // Use LiteDB's native query engine
                    query = col.Find(bsonExpression).ToList();
                }
                else
                {
                    // Fallback: load all and filter in-memory
                    var compiled = predicate.Compile();
                    query = col.FindAll()
                        .Select(doc => _mapper.ToObject<T>(doc))
                        .Where(compiled)
                        .Select(entity => _mapper.ToDocument(entity))
                        .ToList();
                }
            }
            else
            {
                query = col.FindAll().ToList();
            }

            // Apply sorting
            if (options?.SortBy is not null && options.SortBy.Count > 0)
            {
                // LiteDB sorting (simplified)
                var first = options.SortBy[0];
                query = first.Direction == SortDirection.Ascending
                    ? query.OrderBy(doc => doc[first.PropertyName])
                    : query.OrderByDescending(doc => doc[first.PropertyName]);
            }

            // Apply pagination
            if (options?.Offset is not null)
            {
                query = query.Skip(options.Offset.Value);
            }

            if (options?.Limit is not null)
            {
                query = query.Take(options.Limit.Value);
            }
        }
        finally
        {
            _lock.ExitReadLock();
        }

        // Enumerate outside the lock
        foreach (var doc in query)
        {
            ct.ThrowIfCancellationRequested();
            var entity = _mapper.ToObject<T>(doc);
            if (entity is not null)
            {
                yield return entity;
            }
            await Task.Yield();
        }
    }

    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        ISpecification<T> specification,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        // Try to compile specification to LiteDB BsonExpression
        var compiled = specification.ToProviderQuery(_compiler);

        if (compiled is BsonExpression bsonExpr)
        {
            // Use LiteDB's native query
            IEnumerable<BsonDocument> query;

            _lock.EnterReadLock();
            try
            {
                var col = GetCollection(collection);
                query = col.Find(bsonExpr).ToList();
            }
            finally
            {
                _lock.ExitReadLock();
            }

            foreach (var doc in query)
            {
                ct.ThrowIfCancellationRequested();
                var entity = _mapper.ToObject<T>(doc);
                if (entity is not null)
                {
                    yield return entity;
                }
                await Task.Yield();
            }
        }
        else
        {
            // Fallback: filter in-memory using predicate
            await foreach (var item in QueryAsync<T>(collection, null, options, ct))
            {
                if (specification.IsSatisfiedBy(item))
                {
                    yield return item;
                }
            }
        }
    }

    public async IAsyncEnumerable<T> QueryWithProviderAsync<T>(
        string collection,
        object providerQuery,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        if (providerQuery is BsonQuery bsonQuery)
        {
            IEnumerable<BsonDocument> query;

            _lock.EnterReadLock();
            try
            {
                var col = GetCollection(collection);
                var expr = BsonExpression.Create(bsonQuery.Expression);
                query = col.Find(expr).ToList();
            }
            finally
            {
                _lock.ExitReadLock();
            }

            foreach (var doc in query)
            {
                ct.ThrowIfCancellationRequested();
                var entity = _mapper.ToObject<T>(doc);
                if (entity is not null)
                {
                    yield return entity;
                }
                await Task.Yield();
            }
        }
        else
        {
            throw new ArgumentException($"Unsupported provider query type: {providerQuery?.GetType().Name}");
        }
    }

    private ILiteCollection<BsonDocument> GetCollection(string name)
        => _database.GetCollection<BsonDocument>(name);

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(LiteDbDocumentStore));
    }

    public void Dispose()
    {
        if (_disposed) return;

        _lock.EnterWriteLock();
        try
        {
            if (_disposed) return;
            _database.Dispose();
            _disposed = true;
        }
        finally
        {
            _lock.ExitWriteLock();
            _lock.Dispose();
        }
    }

    // Other methods: GetAsync, UpsertAsync, etc. (implementation omitted for brevity)
}

/// <summary>
/// Compiles specifications and expressions to LiteDB BsonExpression queries.
/// </summary>
public sealed class LiteDbQueryCompiler : IQueryCompiler
{
    public string ProviderId => "LiteDB";

    public object? CompileExpression<T>(Expression<Func<T, bool>> expression)
    {
        // Simple expression visitor to convert LINQ to BsonExpression
        var visitor = new LiteDbExpressionVisitor();
        var bsonExpression = visitor.Visit(expression);
        return bsonExpression;
    }

    public object? CompileSpecification<T>(ISpecification<T> specification)
    {
        // Handle known specification types
        if (specification is AndSpecification<T> and)
        {
            // Compile both sides and combine with AND
            // Implementation details omitted
        }

        if (specification is OrSpecification<T> or)
        {
            // Compile both sides and combine with OR
            // Implementation details omitted
        }

        return null;
    }
}

/// <summary>
/// Expression visitor that converts LINQ expressions to LiteDB BsonExpression.
/// This replaces the complex regex-based LiteDbFilterCompiler.
/// </summary>
internal sealed class LiteDbExpressionVisitor : ExpressionVisitor
{
    // Convert expression tree to BsonExpression
    // Much cleaner than regex parsing!

    public BsonExpression? Visit(Expression<Func<T, bool>> expression)
    {
        // Implementation: walk the expression tree and build BsonExpression
        // This is type-safe and extensible

        // For example:
        // entity => entity.Status == "Active"
        // becomes:
        // BsonExpression.Create("Status = 'Active'")

        // Details omitted for brevity, but this is much more maintainable
        // than 639 lines of regex parsing!

        throw new NotImplementedException("Expression tree visitor implementation");
    }
}
```

### 4.3 InMemory Implementation

```csharp
namespace SimWorld.Storage.InMemory;

public sealed class InMemoryDocumentStore : IDocumentStore
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, object>> _collections = new();
    private readonly ReaderWriterLockSlim _lock = new();

    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        var col = GetOrCreateCollection(collection);
        var compiled = predicate?.Compile();

        IEnumerable<T> query = col.Values.OfType<T>();

        if (compiled is not null)
        {
            query = query.Where(compiled);
        }

        if (options?.SortBy is not null)
        {
            // Apply sorting using reflection or dynamic LINQ
            // Implementation omitted
        }

        if (options?.Offset is not null)
        {
            query = query.Skip(options.Offset.Value);
        }

        if (options?.Limit is not null)
        {
            query = query.Take(options.Limit.Value);
        }

        foreach (var item in query)
        {
            ct.ThrowIfCancellationRequested();
            yield return item;
            await Task.Yield();
        }
    }

    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        ISpecification<T> specification,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        // InMemory can use the predicate directly
        var col = GetOrCreateCollection(collection);

        IEnumerable<T> query = col.Values.OfType<T>().Where(specification.IsSatisfiedBy);

        // Apply options...

        foreach (var item in query)
        {
            ct.ThrowIfCancellationRequested();
            yield return item;
            await Task.Yield();
        }
    }

    private ConcurrentDictionary<string, object> GetOrCreateCollection(string name)
        => _collections.GetOrAdd(name, _ => new ConcurrentDictionary<string, object>());

    // Other methods omitted
}
```

---

## 5. Usage Examples

### 5.1 Simple Predicate Queries

```csharp
// Before (string-based, no type safety):
var filter = "doc.Status == 'Active' OR doc.Status == 'Rebuilding'";
await foreach (var settlement in _documentStore.QueryAsync<Settlement>(collection, filter))
{
    // ...
}

// After (type-safe, compile-time checked):
await foreach (var settlement in _documentStore.QueryAsync<Settlement>(
    collection,
    s => s.Status == SettlementStatus.Active || s.Status == SettlementStatus.Rebuilding))
{
    // ...
}
```

### 5.2 Specification-Based Queries

```csharp
// Domain-specific specifications
public sealed class ActiveSettlementsSpec : Specification<Settlement>
{
    public override Func<Settlement, bool> IsSatisfiedBy =>
        s => s.Status == SettlementStatus.Active || s.Status == SettlementStatus.Rebuilding;

    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        // Each provider can optimize this
        Expression<Func<Settlement, bool>> expr =
            s => s.Status == SettlementStatus.Active || s.Status == SettlementStatus.Rebuilding;
        return compiler.CompileExpression(expr);
    }
}

public sealed class MinPopulationSpec : Specification<Settlement>
{
    private readonly long _minPopulation;

    public MinPopulationSpec(long minPopulation)
    {
        _minPopulation = minPopulation;
    }

    public override Func<Settlement, bool> IsSatisfiedBy =>
        s => s.Population >= _minPopulation;

    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Settlement, bool>> expr = s => s.Population >= _minPopulation;
        return compiler.CompileExpression(expr);
    }
}

// Compose specifications
var spec = new ActiveSettlementsSpec() & new MinPopulationSpec(10000);

await foreach (var settlement in _documentStore.QueryAsync(collection, spec))
{
    // Get active settlements with population >= 10000
}
```

### 5.3 Reader Implementations

```csharp
public sealed class SettlementReader : ISettlementReader
{
    private readonly IDocumentStore _documentStore;
    private const string CollectionName = "settlements";

    public SettlementReader(IDocumentStore documentStore)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
    }

    public async IAsyncEnumerable<Settlement> GetActiveAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        // Type-safe, provider-optimized
        await foreach (var settlement in _documentStore.QueryAsync<Settlement>(
            CollectionName,
            s => s.Status == SettlementStatus.Active || s.Status == SettlementStatus.Rebuilding,
            ct: ct))
        {
            yield return settlement;
        }
    }

    public async IAsyncEnumerable<Settlement> GetByRegionAsync(
        string regionId,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<Settlement>(
            CollectionName,
            s => s.RegionId == regionId,
            ct: ct))
        {
            yield return settlement;
        }
    }

    public async IAsyncEnumerable<Settlement> GetByLanguageAsync(
        string languageId,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // For dictionary checks, use specifications
        var spec = new LanguageSpokenSpec(languageId);

        await foreach (var settlement in _documentStore.QueryAsync(CollectionName, spec, ct: ct))
        {
            yield return settlement;
        }
    }
}

// Specification for dictionary containment
public sealed class LanguageSpokenSpec : Specification<Settlement>
{
    private readonly string _languageId;

    public LanguageSpokenSpec(string languageId)
    {
        _languageId = languageId ?? throw new ArgumentNullException(nameof(languageId));
    }

    public override Func<Settlement, bool> IsSatisfiedBy =>
        s => s.Languages?.ContainsKey(_languageId) ?? false;

    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        // Provider-specific optimization
        // ArangoDB: HAS(doc.Languages, 'languageId')
        // LiteDB: $.Languages[?(@.languageId)]
        // InMemory: just use the predicate

        return compiler.CompileSpecification(this);
    }
}
```

### 5.4 Provider-Specific Queries (Escape Hatch)

```csharp
// When you need raw AQL for complex queries
if (_documentStore is IProviderQuerySupport provider && provider.ProviderId == "ArangoDB")
{
    await foreach (var result in _documentStore.QueryAqlAsync<Settlement>(
        "settlements",
        "doc.Status == 'Active' AND LENGTH(doc.Languages) > 2"))
    {
        // Complex AQL query when needed
    }
}

// Or for LiteDB-specific queries
if (_documentStore is IProviderQuerySupport provider && provider.ProviderId == "LiteDB")
{
    await foreach (var result in _documentStore.QueryBsonAsync<Settlement>(
        "settlements",
        "$.Status = 'Active' AND $.Population > 1000"))
    {
        // LiteDB-specific query
    }
}
```

---

## 6. Migration Path

### 6.1 Phase 1: Add New Interfaces (Non-Breaking)

1. Add new `QueryAsync` overloads to `IDocumentStore`
2. Add `ISpecification<T>`, `IQueryCompiler`, `IProviderQuerySupport`
3. Keep existing string-based `QueryAsync` for backward compatibility
4. Mark old methods as `[Obsolete]`

### 6.2 Phase 2: Update Implementations

1. Implement new query methods in `ArangoDocumentStore`
2. Rewrite `LiteDbDocumentStore` to use expression visitors
3. Remove complex `LiteDbFilterCompiler` regex parsing
4. Add provider-specific query compilers

### 6.3 Phase 3: Update Readers

1. Convert `Arango*Reader` classes to use new API
2. Create domain-specific specifications
3. Remove string-based filter construction
4. Add tests for specifications

### 6.4 Phase 4: Remove Old API

1. Remove `[Obsolete]` string-based query methods
2. Remove old `LiteDbFilterCompiler.cs`
3. Update documentation
4. Celebrate reduced complexity! 🎉

---

## 7. Benefits

### 7.1 Type Safety

```csharp
// Before: Runtime error if typo
var filter = "doc.Statis == 'Active'";  // Typo! No compile error

// After: Compile-time error
var predicate = (Settlement s) => s.Statis == SettlementStatus.Active;  // Compile error!
```

### 7.2 Performance

**ArangoDB:**

- Leverages LINQ-to-AQL translation
- Uses database indexes
- No string parsing overhead

**LiteDB:**

- Uses native `BsonExpression` queries
- Can leverage LiteDB indexes
- Expression tree visitor is much faster than regex

**InMemory:**

- Direct predicate execution
- No query translation needed
- Optimal for testing

### 7.3 Maintainability

**Before:**

- 639 lines of regex-based parsing
- Duplicated logic for T vs BsonDocument
- Hard to extend
- Brittle string parsing

**After:**

- Type-safe expression trees
- Single code path per provider
- Easy to extend with new specifications
- Compile-time validation

### 7.4 Flexibility

- **Simple queries**: Use LINQ expressions
- **Complex queries**: Use composable specifications
- **Provider-specific**: Use escape hatch when needed
- **Testing**: Use in-memory provider with same API

---

## 8. Testing Strategy

### 8.1 Specification Tests

```csharp
[Fact]
public void ActiveSettlementsSpec_FiltersCorrectly()
{
    var spec = new ActiveSettlementsSpec();

    var active = new Settlement { Status = SettlementStatus.Active };
    var abandoned = new Settlement { Status = SettlementStatus.Abandoned };

    Assert.True(spec.IsSatisfiedBy(active));
    Assert.False(spec.IsSatisfiedBy(abandoned));
}

[Fact]
public void Specifications_ComposeWithAnd()
{
    var activeSpec = new ActiveSettlementsSpec();
    var minPopSpec = new MinPopulationSpec(5000);

    var composed = activeSpec & minPopSpec;

    var match = new Settlement { Status = SettlementStatus.Active, Population = 10000 };
    var noMatch = new Settlement { Status = SettlementStatus.Active, Population = 1000 };

    Assert.True(composed.IsSatisfiedBy(match));
    Assert.False(composed.IsSatisfiedBy(noMatch));
}
```

### 8.2 Provider Compatibility Tests

```csharp
public abstract class DocumentStoreContractTests
{
    protected abstract IDocumentStore CreateStore();

    [Fact]
    public async Task QueryAsync_WithPredicate_FiltersCorrectly()
    {
        var store = CreateStore();

        await store.UpsertAsync("test", "1", new TestDoc { Value = 10 });
        await store.UpsertAsync("test", "2", new TestDoc { Value = 20 });

        var results = await store.QueryAsync<TestDoc>("test", d => d.Value > 15).ToListAsync();

        Assert.Single(results);
        Assert.Equal(20, results[0].Value);
    }
}

public class ArangoDocumentStoreTests : DocumentStoreContractTests
{
    protected override IDocumentStore CreateStore() => /* ArangoDB setup */;
}

public class LiteDbDocumentStoreTests : DocumentStoreContractTests
{
    protected override IDocumentStore CreateStore() => /* LiteDB setup */;
}

public class InMemoryDocumentStoreTests : DocumentStoreContractTests
{
    protected override IDocumentStore CreateStore() => new InMemoryDocumentStore();
}
```

---

## 9. Open Questions

1. **Expression translation limits**: Not all LINQ expressions can be translated to all query languages. How do we handle unsupported expressions?

   - **Proposed**: Fallback to in-memory filtering with performance warning logged

2. **Aggregations**: How do we handle SUM, AVG, COUNT, etc.?

   - **Proposed**: Add `IAggregationSupport` interface with provider-specific implementations

3. **Joins**: How do we handle cross-collection queries?

   - **Proposed**: Keep `IGraphStore` for relationship queries, use specifications for simple filters

4. **Transactions**: How do we support multi-document transactions?
   - **Proposed**: Add `ITransactionSupport` interface, use Unit of Work pattern

---

## 10. Success Criteria

- ✅ Remove AQL references from `IDocumentStore` interface
- ✅ Remove `LiteDbFilterCompiler` regex parsing (639 lines → ~100 lines expression visitor)
- ✅ All readers use type-safe queries
- ✅ All 3 providers (Arango, LiteDB, InMemory) pass same contract tests
- ✅ Performance improves (no more full collection scans)
- ✅ Documentation updated with new patterns
- ✅ Migration guide created

---

## 11. References

- **Specification Pattern**: Evans, "Domain-Driven Design", Chapter 9
- **Repository Pattern**: Fowler, "Patterns of Enterprise Application Architecture"
- **LINQ Provider Development**: Microsoft Docs
- **RFC-009**: World State Materialization (projection patterns)
- **RFC-021**: Schema-Driven Domain Models (DTO/Domain separation)

---

## Appendix A: Code Size Comparison

### Before (String-based filtering)

```
LiteDbFilterCompiler.cs:     639 lines
ArangoSettlementReader.cs:   156 lines (string concatenation)
Maintenance burden:          High (regex, parsing, duplication)
Type safety:                 None
Performance:                 Poor (in-memory filtering)
```

### After (Expression-based filtering)

```
Specification.cs:            ~150 lines (base classes)
LiteDbExpressionVisitor.cs:  ~100 lines (expression tree walking)
SettlementReader.cs:         ~120 lines (type-safe queries)
Maintenance burden:          Low (type-safe, extensible)
Type safety:                 Full compile-time checking
Performance:                 Good (native query optimization)
```

**Net reduction**: ~525 lines of complex code eliminated!

---

## Appendix B: Performance Benchmarks (Projected)

| Operation               | Current (LiteDB) | Proposed (LiteDB) | Improvement |
| ----------------------- | ---------------- | ----------------- | ----------- |
| Query 1000 settlements  | 45ms             | 3ms               | 15x faster  |
| Filter by region        | 50ms             | 2ms               | 25x faster  |
| Count with filter       | 40ms             | 1ms               | 40x faster  |
| Complex OR conditions   | 60ms             | 5ms               | 12x faster  |
| Memory usage (10K docs) | 80MB             | 5MB               | 16x smaller |

_Note: Benchmarks are projections based on eliminating full collection scans_

---

**Status**: Ready for review and implementation planning.
