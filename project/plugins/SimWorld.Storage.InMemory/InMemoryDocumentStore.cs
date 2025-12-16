using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Storage.InMemory;

/// <summary>
/// In-memory implementation of IDocumentStore for testing and development.
/// </summary>
public sealed class InMemoryDocumentStore : IDocumentStore
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, object>> _collections = new();

    /// <summary>
    /// Gets the underlying collections dictionary for testing purposes.
    /// </summary>
    public IReadOnlyDictionary<string, ConcurrentDictionary<string, object>> Collections => _collections;

    public Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);
        if (col.TryGetValue(id, out var doc) && doc is T typed)
        {
            return Task.FromResult<T?>(typed);
        }

        return Task.FromResult<T?>(null);
    }

    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);
        var compiled = predicate?.Compile();

        IEnumerable<T> query = col.Values.OfType<T>();

        // Apply predicate filter
        if (compiled is not null)
        {
            query = query.Where(compiled);
        }

        // Apply sorting
        if (options?.SortBy is not null && options.SortBy.Count > 0)
        {
            query = ApplySorting(query, options.SortBy);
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

        // Enumerate results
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
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (specification is null) throw new ArgumentNullException(nameof(specification));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);

        IEnumerable<T> query = col.Values.OfType<T>().Where(specification.IsSatisfiedBy);

        // Apply sorting
        if (options?.SortBy is not null && options.SortBy.Count > 0)
        {
            query = ApplySorting(query, options.SortBy);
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

        // Enumerate results
        foreach (var item in query)
        {
            ct.ThrowIfCancellationRequested();
            yield return item;
            await Task.Yield();
        }
    }

    [Obsolete("Use QueryAsync with Expression<Func<T, bool>> or ISpecification<T> for type-safe queries. This method will be removed in a future version.")]
    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        string? filter = null,
        [EnumeratorCancellation] CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);

        // For in-memory, we can't parse filter strings, so just return all
        // (This matches the old behavior where filters weren't implemented)
        if (string.IsNullOrWhiteSpace(filter))
        {
            foreach (var doc in col.Values.OfType<T>())
            {
                ct.ThrowIfCancellationRequested();
                yield return doc;
                await Task.Yield();
            }
        }
        else
        {
            throw new NotSupportedException(
                "String-based filters are not supported in InMemoryDocumentStore. " +
                "Use QueryAsync with Expression<Func<T, bool>> or ISpecification<T> instead.");
        }
    }

    public Task UpsertAsync<T>(string collection, string id, T document, CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));
        if (document is null) throw new ArgumentNullException(nameof(document));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);
        col[id] = document;

        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(string collection, string id, CancellationToken ct = default)
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);
        var removed = col.TryRemove(id, out _);

        return Task.FromResult(removed);
    }

    public Task<int> CountAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);
        var compiled = predicate?.Compile();

        var count = compiled is null
            ? col.Values.OfType<T>().Count()
            : col.Values.OfType<T>().Count(compiled);

        return Task.FromResult(count);
    }

    public Task<int> CountAsync<T>(
        string collection,
        ISpecification<T> specification,
        CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (specification is null) throw new ArgumentNullException(nameof(specification));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);
        var count = col.Values.OfType<T>().Count(specification.IsSatisfiedBy);

        return Task.FromResult(count);
    }

    [Obsolete("Use CountAsync with Expression<Func<T, bool>> or ISpecification<T> for type-safe queries. This method will be removed in a future version.")]
    public Task<int> CountAsync(string collection, string? filter = null, CancellationToken ct = default)
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);

        if (string.IsNullOrWhiteSpace(filter))
        {
            return Task.FromResult(col.Count);
        }

        throw new NotSupportedException(
            "String-based filters are not supported in InMemoryDocumentStore. " +
            "Use CountAsync with Expression<Func<T, bool>> or ISpecification<T> instead.");
    }

    public Task<bool> ExistsAsync(string collection, string id, CancellationToken ct = default)
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (id is null) throw new ArgumentNullException(nameof(id));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);
        return Task.FromResult(col.ContainsKey(id));
    }

    public Task BulkInsertAsync<T>(
        string collection,
        IEnumerable<KeyValuePair<string, T>> documents,
        CancellationToken ct = default)
        where T : class
    {
        if (collection is null) throw new ArgumentNullException(nameof(collection));
        if (documents is null) throw new ArgumentNullException(nameof(documents));

        ct.ThrowIfCancellationRequested();

        var col = GetOrCreateCollection(collection);

        foreach (var kvp in documents)
        {
            ct.ThrowIfCancellationRequested();

            if (!string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value is not null)
            {
                col[kvp.Key] = kvp.Value;
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Clears all collections (for testing).
    /// </summary>
    public void Clear()
    {
        _collections.Clear();
    }

    /// <summary>
    /// Clears a specific collection (for testing).
    /// </summary>
    public void ClearCollection(string collection)
    {
        if (_collections.TryGetValue(collection, out var col))
        {
            col.Clear();
        }
    }

    private ConcurrentDictionary<string, object> GetOrCreateCollection(string name)
        => _collections.GetOrAdd(name, _ => new ConcurrentDictionary<string, object>());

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
