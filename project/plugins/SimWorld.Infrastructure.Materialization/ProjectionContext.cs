using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Events.Materialization;
using SimWorld.Storage.ArangoDB;
using SimWorld.Time;

namespace SimWorld.Infrastructure.Materialization;

/// <summary>
/// ArangoDB-backed implementation of <see cref="IProjectionContext"/>.
/// Provides basic document operations for a single world at a specific tick.
/// </summary>
public sealed class ArangoProjectionContext : IProjectionContext
{
    private readonly ArangoDbContext _dbContext;

    /// <inheritdoc />
    public string WorldId { get; }

    /// <inheritdoc />
    public CanonicalTick CurrentTick { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ArangoProjectionContext"/> class.
    /// </summary>
    /// <param name="dbContext">The ArangoDB context providing database connections.</param>
    /// <param name="worldId">Identifier of the world being projected.</param>
    /// <param name="currentTick">The current canonical tick for the projection.</param>
    public ArangoProjectionContext(ArangoDbContext dbContext, string worldId, CanonicalTick currentTick)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        WorldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        CurrentTick = currentTick;
    }

    /// <inheritdoc />
    public Task<T?> GetAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
    {
        if (collection is null)
        {
            throw new ArgumentNullException(nameof(collection));
        }

        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        return Task.Run<T?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var db = _dbContext.CreateDatabase();
                // We rely on ArangoDB.Client's type mapping for the actual
                // collection binding. Prefer server-side filtering by identifier
                // when possible to avoid full collection scans.
                var query = db.Query<T>();

                var idFilter = BuildIdFilterExpression<T>(id);
                if (idFilter is not null)
                {
                    return query.Where(idFilter).FirstOrDefault();
                }

                // Fallback: perform in-memory filtering when we cannot
                // construct a strongly-typed identifier predicate.
                var documents = query.ToList();

                foreach (var document in documents)
                {
                    var documentId = GetDocumentId(document);
                    if (string.Equals(documentId, id, StringComparison.Ordinal))
                    {
                        return document;
                    }
                }

                return default;
            }
            catch (Exception ex)
            {
                throw CreateProjectionException($"Failed to get document '{id}' from collection '{collection}'.", ex);
            }
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpsertAsync<T>(string collection, T document, CancellationToken cancellationToken = default)
    {
        if (collection is null)
        {
            throw new ArgumentNullException(nameof(collection));
        }

        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var db = _dbContext.CreateDatabase();

                // Simple upsert semantics: remove existing documents with the
                // same identifier (if any), then insert the new document.
                var targetId = GetDocumentId(document);

                if (!string.IsNullOrEmpty(targetId))
                {
                    var query = db.Query<T>();
                    var idFilter = BuildIdFilterExpression<T>(targetId);

                    IReadOnlyList<T> existingDocuments;

                    if (idFilter is not null)
                    {
                        existingDocuments = query.Where(idFilter).ToList();
                    }
                    else
                    {
                        // Fallback: in-memory filtering when we cannot build
                        // a strongly-typed predicate for the identifier.
                        var allDocuments = query.ToList();
                        var toRemoveById = new List<T>();

                        foreach (var existing in allDocuments)
                        {
                            var existingId = GetDocumentId(existing);
                            if (string.Equals(existingId, targetId, StringComparison.Ordinal))
                            {
                                toRemoveById.Add(existing);
                            }
                        }

                        existingDocuments = toRemoveById;
                    }

                    foreach (var existing in existingDocuments)
                    {
                        db.Remove<T>(existing);
                    }
                }

                db.Insert<T>(document);
            }
            catch (Exception ex)
            {
                throw CreateProjectionException($"Failed to upsert document into collection '{collection}'.", ex);
            }
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
    {
        if (collection is null)
        {
            throw new ArgumentNullException(nameof(collection));
        }

        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var db = _dbContext.CreateDatabase();
                var query = db.Query<T>();

                var idFilter = BuildIdFilterExpression<T>(id);

                IReadOnlyList<T> documents;

                if (idFilter is not null)
                {
                    documents = query.Where(idFilter).ToList();
                }
                else
                {
                    var allDocuments = query.ToList();
                    var toRemoveById = new List<T>();

                    foreach (var document in allDocuments)
                    {
                        var documentId = GetDocumentId(document);
                        if (string.Equals(documentId, id, StringComparison.Ordinal))
                        {
                            toRemoveById.Add(document);
                        }
                    }

                    documents = toRemoveById;
                }

                foreach (var document in documents)
                {
                    db.Remove<T>(document);
                }
            }
            catch (Exception ex)
            {
                throw CreateProjectionException($"Failed to delete document '{id}' from collection '{collection}'.", ex);
            }
        }, cancellationToken);
    }

    private static Expression<Func<T, bool>>? BuildIdFilterExpression<T>(string id)
    {
        var type = typeof(T);

        // Common identifier property names used in Sim-World documents.
        var idProperty = type.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)
                         ?? type.GetProperty("Key", BindingFlags.Public | BindingFlags.Instance)
                         ?? type.GetProperty("_key", BindingFlags.Public | BindingFlags.Instance);

        if (idProperty is null || idProperty.PropertyType != typeof(string))
        {
            return null;
        }

        var parameter = Expression.Parameter(typeof(T), "d");
        var property = Expression.Property(parameter, idProperty);
        var constant = Expression.Constant(id, typeof(string));
        var body = Expression.Equal(property, constant);

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }

    private InvalidOperationException CreateProjectionException(string message, Exception inner)
    {
        var fullMessage = $"{message} WorldId='{WorldId}', Tick={CurrentTick.Value}.";
        return new InvalidOperationException(fullMessage, inner);
    }

    private static string? GetDocumentId(object? document)
    {
        if (document is null)
        {
            return null;
        }

        var type = document.GetType();

        // Common identifier property names used in Sim-World documents.
        var idProperty = type.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)
                         ?? type.GetProperty("Key", BindingFlags.Public | BindingFlags.Instance)
                         ?? type.GetProperty("_key", BindingFlags.Public | BindingFlags.Instance);

        if (idProperty is null)
        {
            return null;
        }

        var value = idProperty.GetValue(document);
        return value as string;
    }
}
