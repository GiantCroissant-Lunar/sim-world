using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using LiteDB;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Documents.LiteDB.Filter;

namespace SimWorld.Storage.Documents.LiteDB;

public sealed class LiteDbDocumentStore : IDocumentStore, IProviderQuerySupport, IDisposable
{
    private readonly LiteDatabase _database;
    private readonly BsonMapper _mapper;
    private readonly LiteDbQueryCompiler _compiler;
    private readonly object _lock = new();
    private bool _disposed;

    public string ProviderId => "LiteDB";

    public LiteDbDocumentStore(LiteDbDocumentStoreOptions options)
    {
        if (options is null) throw new ArgumentNullException(nameof(options));

        var connectionString = string.IsNullOrWhiteSpace(options.ConnectionString)
            ? "Filename=simworld-documents.db;Connection=shared"
            : options.ConnectionString;

        _mapper = new BsonMapper
        {
            EnumAsInteger = false
        };

        _database = new LiteDatabase(connectionString, _mapper);
        _compiler = new LiteDbQueryCompiler();
    }

    public Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default) where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);
            var doc = col.FindById(id);
            if (doc is null)
            {
                return Task.FromResult<T?>(null);
            }

            var entity = _mapper.ToObject<T>(doc);
            return Task.FromResult<T?>(entity);
        }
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

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            if (predicate is not null)
            {
                // Try to compile predicate to BsonExpression
                var bsonExpr = _compiler.CompileExpression(predicate) as BsonExpression;

                if (bsonExpr is not null)
                {
                    // Use LiteDB's native query
                    query = col.Find(bsonExpr).ToList();
                }
                else
                {
                    // Fallback: load all and filter in-memory
                    var compiled = predicate.Compile();
                    query = col.FindAll()
                        .Select(doc => _mapper.ToObject<T>(doc))
                        .Where(entity => entity is not null && compiled(entity))
                        .Select(entity => _mapper.ToDocument(entity!))
                        .ToList();
                }
            }
            else
            {
                query = col.FindAll().ToList();
            }

            // Apply sorting and pagination in-memory for now
            // (LiteDB supports sorting, but it's simpler to do this consistently)
            if (options is not null)
            {
                var entities = query.Select(doc => _mapper.ToObject<T>(doc)).Where(e => e is not null).ToList();

                if (options.SortBy is not null && options.SortBy.Count > 0)
                {
                    entities = ApplySorting(entities!, options.SortBy).ToList();
                }

                if (options.Offset is not null)
                {
                    entities = entities.Skip(options.Offset.Value).ToList();
                }

                if (options.Limit is not null)
                {
                    entities = entities.Take(options.Limit.Value).ToList();
                }

                query = entities.Select(e => _mapper.ToDocument(e!));
            }
        }

        // Enumerate outside lock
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
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (specification is null) throw new ArgumentNullException(nameof(specification));

        IEnumerable<BsonDocument> query;

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            // Try to compile specification to BsonExpression
            var bsonExpr = specification.ToProviderQuery(_compiler) as BsonExpression;

            if (bsonExpr is not null)
            {
                // Use LiteDB's native query
                query = col.Find(bsonExpr).ToList();
            }
            else
            {
                // Fallback: load all and filter in-memory
                query = col.FindAll()
                    .Select(doc => _mapper.ToObject<T>(doc))
                    .Where(entity => entity is not null && specification.IsSatisfiedBy(entity))
                    .Select(entity => _mapper.ToDocument(entity!))
                    .ToList();
            }

            // Apply sorting and pagination
            if (options is not null)
            {
                var entities = query.Select(doc => _mapper.ToObject<T>(doc)).Where(e => e is not null).ToList();

                if (options.SortBy is not null && options.SortBy.Count > 0)
                {
                    entities = ApplySorting(entities!, options.SortBy).ToList();
                }

                if (options.Offset is not null)
                {
                    entities = entities.Skip(options.Offset.Value).ToList();
                }

                if (options.Limit is not null)
                {
                    entities = entities.Take(options.Limit.Value).ToList();
                }

                query = entities.Select(e => _mapper.ToDocument(e!));
            }
        }

        // Enumerate outside lock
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

    [Obsolete("Use QueryAsync with Expression<Func<T, bool>> or ISpecification<T> for type-safe queries. This method will be removed in a future version.")]
    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        string? filter = null,
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        List<BsonDocument> docs;

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            docs = GetCollection(collection).FindAll().ToList();
        }

        var predicate = LiteDbFilterCompiler.Compile<T>(filter);

        foreach (var doc in docs)
        {
            ct.ThrowIfCancellationRequested();

            var entity = _mapper.ToObject<T>(doc);
            if (entity is null)
            {
                continue;
            }

            bool matched;
            try
            {
                matched = predicate(entity);
            }
            catch
            {
                matched = false;
            }

            if (matched)
            {
                yield return entity;
            }

            await Task.Yield();
        }
    }

    public async IAsyncEnumerable<T> QueryWithProviderAsync<T>(
        string collection,
        object providerQuery,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (providerQuery is null) throw new ArgumentNullException(nameof(providerQuery));

        IEnumerable<BsonDocument> query;

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            if (providerQuery is string bsonQueryString)
            {
                var expr = BsonExpression.Create(bsonQueryString);
                query = col.Find(expr).ToList();
            }
            else if (providerQuery is BsonExpression bsonExpr)
            {
                query = col.Find(bsonExpr).ToList();
            }
            else
            {
                throw new ArgumentException($"Unsupported provider query type: {providerQuery.GetType().Name}", nameof(providerQuery));
            }

            // Apply sorting and pagination
            if (options is not null)
            {
                var entities = query.Select(doc => _mapper.ToObject<T>(doc)).Where(e => e is not null).ToList();

                if (options.SortBy is not null && options.SortBy.Count > 0)
                {
                    entities = ApplySorting(entities!, options.SortBy).ToList();
                }

                if (options.Offset is not null)
                {
                    entities = entities.Skip(options.Offset.Value).ToList();
                }

                if (options.Limit is not null)
                {
                    entities = entities.Take(options.Limit.Value).ToList();
                }

                query = entities.Select(e => _mapper.ToDocument(e!));
            }
        }

        // Enumerate outside lock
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

    public Task UpsertAsync<T>(string collection, string id, T document, CancellationToken ct = default) where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));
        if (document is null) throw new ArgumentNullException(nameof(document));

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            var doc = _mapper.ToDocument(document);
            doc["_id"] = id;

            if (!doc.ContainsKey("Id"))
            {
                doc["Id"] = id;
            }

            if (!doc.ContainsKey("Key"))
            {
                doc["Key"] = id;
            }

            col.Upsert(doc);
            return Task.CompletedTask;
        }
    }

    public Task<bool> DeleteAsync(string collection, string id, CancellationToken ct = default)
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);
            var deleted = col.Delete(id);
            return Task.FromResult(deleted);
        }
    }

    public Task<int> CountAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            if (predicate is null)
            {
                return Task.FromResult(col.Count());
            }

            // Try to compile predicate to BsonExpression
            var bsonExpr = _compiler.CompileExpression(predicate) as BsonExpression;

            if (bsonExpr is not null)
            {
                // Use LiteDB's native count
                return Task.FromResult(col.Count(bsonExpr));
            }

            // Fallback: count in-memory
            var compiled = predicate.Compile();
            var count = col.FindAll()
                .Select(doc => _mapper.ToObject<T>(doc))
                .Count(entity => entity is not null && compiled(entity));

            return Task.FromResult(count);
        }
    }

    public Task<int> CountAsync<T>(
        string collection,
        ISpecification<T> specification,
        CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (specification is null) throw new ArgumentNullException(nameof(specification));

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            // Try to compile specification to BsonExpression
            var bsonExpr = specification.ToProviderQuery(_compiler) as BsonExpression;

            if (bsonExpr is not null)
            {
                // Use LiteDB's native count
                return Task.FromResult(col.Count(bsonExpr));
            }

            // Fallback: count in-memory
            var count = col.FindAll()
                .Select(doc => _mapper.ToObject<T>(doc))
                .Count(entity => entity is not null && specification.IsSatisfiedBy(entity));

            return Task.FromResult(count);
        }
    }

    [Obsolete("Use CountAsync with Expression<Func<T, bool>> or ISpecification<T> for type-safe queries. This method will be removed in a future version.")]
    public Task<int> CountAsync(string collection, string? filter = null, CancellationToken ct = default)
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        List<BsonDocument> docs;
        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            docs = GetCollection(collection).FindAll().ToList();
        }

        if (string.IsNullOrWhiteSpace(filter))
        {
            return Task.FromResult(docs.Count);
        }

        var predicate = LiteDbFilterCompiler.CompileBson(filter);
        var count = 0;

        foreach (var doc in docs)
        {
            ct.ThrowIfCancellationRequested();

            bool matched;
            try
            {
                matched = predicate(doc);
            }
            catch
            {
                matched = false;
            }

            if (matched)
            {
                count++;
            }
        }

        return Task.FromResult(count);
    }

    public Task<bool> ExistsAsync(string collection, string id, CancellationToken ct = default)
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);
            return Task.FromResult(col.Exists(Query.EQ("_id", id)));
        }
    }

    public Task BulkInsertAsync<T>(
        string collection,
        IEnumerable<KeyValuePair<string, T>> documents,
        CancellationToken ct = default) where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (documents is null) throw new ArgumentNullException(nameof(documents));

        lock (_lock)
        {
            ThrowIfDisposed();
            ct.ThrowIfCancellationRequested();

            var col = GetCollection(collection);

            _database.BeginTrans();
            try
            {
                foreach (var kvp in documents)
                {
                    ct.ThrowIfCancellationRequested();

                    var id = kvp.Key;
                    var document = kvp.Value;
                    if (string.IsNullOrWhiteSpace(id) || document is null)
                    {
                        continue;
                    }

                    var doc = _mapper.ToDocument(document);
                    doc["_id"] = id;

                    if (!doc.ContainsKey("Id"))
                    {
                        doc["Id"] = id;
                    }

                    if (!doc.ContainsKey("Key"))
                    {
                        doc["Key"] = id;
                    }

                    col.Upsert(doc);
                }

                _database.Commit();
            }
            catch
            {
                _database.Rollback();
                throw;
            }

            return Task.CompletedTask;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _database.Dispose();
            _disposed = true;
        }
    }

    private ILiteCollection<BsonDocument> GetCollection(string name)
    {
        return _database.GetCollection<BsonDocument>(name);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(LiteDbDocumentStore));
        }
    }

    private static IEnumerable<T> ApplySorting<T>(IEnumerable<T> query, IReadOnlyList<SortExpression> sortExpressions)
    {
        if (sortExpressions.Count == 0)
        {
            return query;
        }

        // Apply first sort
        var first = sortExpressions[0];
        IOrderedEnumerable<T> ordered = first.Direction == SortDirection.Ascending
            ? query.OrderBy(GetPropertyValue<T>(first.PropertyName))
            : query.OrderByDescending(GetPropertyValue<T>(first.PropertyName));

        // Apply subsequent sorts
        for (int i = 1; i < sortExpressions.Count; i++)
        {
            var sort = sortExpressions[i];
            ordered = sort.Direction == SortDirection.Ascending
                ? ordered.ThenBy(GetPropertyValue<T>(sort.PropertyName))
                : ordered.ThenByDescending(GetPropertyValue<T>(sort.PropertyName));
        }

        return ordered;
    }

    private static Func<T, object?> GetPropertyValue<T>(string propertyName)
    {
        var type = typeof(T);
        var property = type.GetProperty(propertyName,
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.IgnoreCase);

        if (property is null)
        {
            throw new ArgumentException($"Property '{propertyName}' not found on type '{type.Name}'.", nameof(propertyName));
        }

        return entity => property.GetValue(entity);
    }
}
