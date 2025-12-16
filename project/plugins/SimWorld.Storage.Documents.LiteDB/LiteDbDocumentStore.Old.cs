using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LiteDB;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Documents.LiteDB.Filter;

namespace SimWorld.Storage.Documents.LiteDB;

public sealed class LiteDbDocumentStore : IDocumentStore, IDisposable
{
    private readonly LiteDatabase _database;
    private readonly BsonMapper _mapper;
    private readonly object _lock = new();
    private bool _disposed;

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
        string? filter = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default) where T : class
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
}
