using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Events.Materialization.Models;
using SimWorld.Storage.ArangoDB;
using SimWorld.Time;

namespace SimWorld.Infrastructure.Materialization;

/// <summary>
/// Manages projection checkpoints stored in ArangoDB for each projector/world pair.
/// </summary>
public sealed class CheckpointManager
{
    private readonly ArangoDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckpointManager"/> class.
    /// </summary>
    /// <param name="context">ArangoDB context used to access the projection checkpoint collection.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <c>null</c>.</exception>
    public CheckpointManager(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Gets the checkpoint for the specified projector/world combination, or <c>null</c> if none exists.
    /// </summary>
    /// <param name="projectorId">Identifier of the projector.</param>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task<ProjectionCheckpoint?> GetCheckpointAsync(
        string projectorId,
        string worldId,
        CancellationToken cancellationToken = default)
    {
        if (projectorId is null) throw new ArgumentNullException(nameof(projectorId));
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        return Task.Run<ProjectionCheckpoint?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var document = db.Query<ArangoProjectionCheckpointDocument>()
                .FirstOrDefault(cp => cp.ProjectorId == projectorId && cp.WorldId == worldId);

            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <summary>
    /// Inserts or updates a checkpoint for the specified projector/world combination.
    /// </summary>
    /// <param name="checkpoint">Checkpoint to persist.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The persisted checkpoint.</returns>
    public Task<ProjectionCheckpoint> UpsertCheckpointAsync(
        ProjectionCheckpoint checkpoint,
        CancellationToken cancellationToken = default)
    {
        if (checkpoint is null) throw new ArgumentNullException(nameof(checkpoint));

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var existing = db.Query<ArangoProjectionCheckpointDocument>()
                .FirstOrDefault(cp => cp.ProjectorId == checkpoint.ProjectorId && cp.WorldId == checkpoint.WorldId);

            var document = ToDocument(checkpoint);

            if (existing is null)
            {
                document.Key = ComposeKey(checkpoint.ProjectorId, checkpoint.WorldId);
                db.Insert<ArangoProjectionCheckpointDocument>(document);
            }
            else
            {
                document.Key = existing.Key;
                db.UpdateById<ArangoProjectionCheckpointDocument>(document.Key, document);
            }

            return checkpoint;
        }, cancellationToken);
    }

    private static string ComposeKey(string projectorId, string worldId)
        => string.Concat(projectorId, ":", worldId);

    private static ProjectionCheckpoint ToDomain(ArangoProjectionCheckpointDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        return new ProjectionCheckpoint
        {
            ProjectorId = document.ProjectorId,
            WorldId = document.WorldId,
            LastProcessedTick = CanonicalTick.FromLong(document.LastProcessedTick),
            LastProcessedEventHash = document.LastProcessedEventHash,
            UpdatedAt = document.UpdatedAt
        };
    }

    private static ArangoProjectionCheckpointDocument ToDocument(ProjectionCheckpoint checkpoint)
    {
        if (checkpoint is null) throw new ArgumentNullException(nameof(checkpoint));

        return new ArangoProjectionCheckpointDocument
        {
            ProjectorId = checkpoint.ProjectorId,
            WorldId = checkpoint.WorldId,
            LastProcessedTick = checkpoint.LastProcessedTick.Value,
            LastProcessedEventHash = checkpoint.LastProcessedEventHash,
            UpdatedAt = checkpoint.UpdatedAt
        };
    }

    [CollectionProperty(CollectionName = CollectionName)]
    private sealed class ArangoProjectionCheckpointDocument
    {
        public const string CollectionName = "projection_checkpoints";

        [DocumentProperty(Identifier = IdentifierType.Key)]
        public string Key { get; set; } = string.Empty;

        public string ProjectorId { get; set; } = string.Empty;

        public string WorldId { get; set; } = string.Empty;

        public long LastProcessedTick { get; set; }

        public string LastProcessedEventHash { get; set; } = string.Empty;

        public DateTimeOffset UpdatedAt { get; set; }
    }
}
