using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Storage;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB-backed implementation of <see cref="ISnapshotStore"/> that
/// persists <see cref="WorldSnapshot"/> documents in the <c>snapshots</c>
/// collection using <see cref="ArangoWorldSnapshotDocument"/> as the stored
/// representation.
/// </summary>
public sealed class ArangoSnapshotStore : ISnapshotStore
{
    private readonly IArangoSnapshotDatabase _database;

    /// <summary>
    /// Initializes a new instance of the <see cref="ArangoSnapshotStore"/> class
    /// using the default ArangoDB client implementation.
    /// </summary>
    /// <param name="database">The ArangoDB database instance to use for all operations.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="database"/> is <c>null</c>.</exception>
    public ArangoSnapshotStore(IArangoDatabase database)
        : this(new ArangoSnapshotDatabaseAdapter(database))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ArangoSnapshotStore"/> class
    /// using a custom snapshot database abstraction. This overload exists
    /// primarily to support unit testing.
    /// </summary>
    /// <param name="database">Snapshot database abstraction.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="database"/> is <c>null</c>.</exception>
    public ArangoSnapshotStore(IArangoSnapshotDatabase database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    /// <inheritdoc />
    public Task SaveSnapshotAsync(WorldSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var document = ToDocument(snapshot);
            _database.InsertSnapshot(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<WorldSnapshot?> GetNearestSnapshotAsync(string worldId, long tick, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        return Task.Run<WorldSnapshot?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var query = _database.QuerySnapshots()
                .Where(s => s.WorldId == worldId && s.Tick <= tick)
                .OrderByDescending(s => s.Tick)
                .ThenByDescending(s => s.CreatedAt)
                .Take(1);

            var document = query.FirstOrDefault();
            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    private static ArangoWorldSnapshotDocument ToDocument(WorldSnapshot snapshot)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        return new ArangoWorldSnapshotDocument
        {
            Id = $"{snapshot.WorldId}:{snapshot.Tick}",
            WorldId = snapshot.WorldId,
            Tick = snapshot.Tick,
            ChainHash = snapshot.ChainHash,
            CreatedAt = snapshot.CreatedAt,
            State = snapshot.State.RootElement.GetRawText()
        };
    }

    private static WorldSnapshot ToDomain(ArangoWorldSnapshotDocument document)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        var state = JsonDocument.Parse(document.State);

        return new WorldSnapshot
        {
            WorldId = document.WorldId,
            Tick = document.Tick,
            ChainHash = document.ChainHash,
            CreatedAt = document.CreatedAt,
            State = state
        };
    }
}
