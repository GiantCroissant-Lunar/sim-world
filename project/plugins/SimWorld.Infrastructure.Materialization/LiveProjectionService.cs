using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using SimWorld.Storage;
using SimWorld.Time;
using SimWorld.Infrastructure.Materialization.Snapshots;

namespace SimWorld.Infrastructure.Materialization;

/// <summary>
/// Service responsible for projecting world events into materialized state
/// using registered <see cref="IEventProjector"/> instances.
/// </summary>
public sealed class LiveProjectionService
{
    private static readonly string[] LayerOrder =
    {
        "World",
        "Spatial",
        "Geology",
        "Climate",
        "Hydrology",
        "Species",
        "Culture",
        "Settlement",
        "Political",
        "Language"
    };

    private readonly SimWorld.Storage.IEventStore _eventStore;
    private readonly IReadOnlyList<IEventProjector> _projectors;
    private readonly Func<string, CanonicalTick, IProjectionContext> _contextFactory;
    private readonly Func<ProjectionCheckpoint, CancellationToken, Task>? _checkpointWriter;
    private readonly Func<Exception, WorldEvent, IEventProjector, CancellationToken, Task>? _errorHandler;
    private readonly MigrationChain? _migrationChain;
    private readonly EventSchemaRegistry? _schemaRegistry;
    private readonly ISnapshotPolicy? _snapshotPolicy;
    private readonly SnapshotService? _snapshotService;

    private sealed class SnapshotTrackingState
    {
        public CanonicalTick LastSnapshotTick { get; set; }
        public DateTimeOffset LastSnapshotTime { get; set; }
        public int EventsSinceLastSnapshot { get; set; }
    }

    private readonly Dictionary<string, SnapshotTrackingState> _snapshotTracking =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveProjectionService"/> class.
    /// </summary>
    /// <param name="eventStore">Event store used for catch-up operations.</param>
    /// <param name="projectors">Registered projectors that handle specific event types and layers.</param>
    /// <param name="contextFactory">Factory for creating projection contexts per world/tick.</param>
    /// <param name="checkpointWriter">
    /// Optional delegate invoked after successfully projecting an event for a projector to persist
    /// a <see cref="ProjectionCheckpoint"/>.
    /// </param>
    /// <param name="errorHandler">
    /// Optional delegate invoked when a projector throws while processing an event. When provided,
    /// errors are passed to this handler and processing continues with remaining projectors.
    /// </param>
    /// <param name="migrationChain">Optional migration chain for upgrading old event schemas.</param>
    /// <param name="schemaRegistry">Optional schema registry for version tracking (required if migrationChain is provided).</param>
    /// <param name="snapshotPolicy">Optional snapshot policy controlling when snapshots are created.</param>
    /// <param name="snapshotService">Optional snapshot service used to create snapshots when the policy triggers.</param>
    /// <exception cref="ArgumentNullException">Thrown when required arguments are null.</exception>
    /// <exception cref="ArgumentException">Thrown when migrationChain is provided without schemaRegistry.</exception>
    public LiveProjectionService(
        SimWorld.Storage.IEventStore eventStore,
        IEnumerable<IEventProjector> projectors,
        Func<string, CanonicalTick, IProjectionContext> contextFactory,
        Func<ProjectionCheckpoint, CancellationToken, Task>? checkpointWriter = null,
        Func<Exception, WorldEvent, IEventProjector, CancellationToken, Task>? errorHandler = null,
        MigrationChain? migrationChain = null,
        EventSchemaRegistry? schemaRegistry = null,
        ISnapshotPolicy? snapshotPolicy = null,
        SnapshotService? snapshotService = null)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        if (projectors is null) throw new ArgumentNullException(nameof(projectors));
        _projectors = projectors.ToArray();
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        _checkpointWriter = checkpointWriter;
        _errorHandler = errorHandler;
        _migrationChain = migrationChain;
        _schemaRegistry = schemaRegistry;
        _snapshotPolicy = snapshotPolicy;
        _snapshotService = snapshotService;

        if (_migrationChain is not null && _schemaRegistry is null)
        {
            throw new ArgumentException(
                "Schema registry is required when migration chain is provided.",
                nameof(schemaRegistry));
        }
    }

    /// <summary>
    /// Processes a single world event by routing it to the appropriate projectors
    /// and applying them in domain-layer order.
    /// </summary>
    /// <param name="evt">The event to process.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task ProcessEventAsync(WorldEvent evt, CancellationToken cancellationToken = default)
    {
        if (evt is null) throw new ArgumentNullException(nameof(evt));

        cancellationToken.ThrowIfCancellationRequested();

        // Migrate event payload to latest schema if migration chain is available
        var processedEvent = evt;
        if (_migrationChain is not null && _schemaRegistry is not null)
        {
            var latestVersion = _schemaRegistry.GetLatestVersion(evt.EventType);

            // Only migrate if there's a newer version available
            if (latestVersion > 0 && evt.SchemaVersion < latestVersion)
            {
                try
                {
                    var migratedPayload = _migrationChain.MigrateToLatest(
                        evt.EventType,
                        evt.SchemaVersion,
                        evt.Payload,
                        _schemaRegistry);

                    // Create a new event instance with the migrated payload
                    // Note: Hash and other immutable fields remain unchanged
                    processedEvent = evt with { Payload = migratedPayload };
                }
                catch (MigrationException)
                {
                    // If migration fails, re-throw to let caller handle it
                    throw;
                }
            }
        }

        var context = _contextFactory(processedEvent.WorldId, CanonicalTick.FromLong(processedEvent.Tick));

        var applicableProjectors = _projectors
            .Where(p => p.HandledEventTypes.Contains(processedEvent.EventType))
            .OrderBy(p => GetLayerIndex(p.DomainLayer))
            .ToList();

        foreach (var projector in applicableProjectors)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await projector.ApplyAsync(processedEvent, context, cancellationToken).ConfigureAwait(false);

                if (_checkpointWriter is not null)
                {
                    var checkpoint = new ProjectionCheckpoint
                    {
                        ProjectorId = projector.GetType().Name,
                        WorldId = processedEvent.WorldId,
                        LastProcessedTick = CanonicalTick.FromLong(processedEvent.Tick),
                        LastProcessedEventHash = processedEvent.Hash,
                        UpdatedAt = DateTimeOffset.UtcNow
                    };

                    await _checkpointWriter(checkpoint, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (_errorHandler is not null)
                {
                    await _errorHandler(ex, evt, projector, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    throw;
                }
            }
        }

        // Evaluate snapshot policy after successfully projecting the event.
        await EvaluateSnapshotAsync(processedEvent, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Replays events for a world starting at the specified tick and projects
    /// them into materialized state.
    /// </summary>
    /// <param name="worldId">Identifier of the world to catch up.</param>
    /// <param name="fromTick">Inclusive lower bound on tick to start replaying from.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task CatchUpFromAsync(string worldId, CanonicalTick fromTick, CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var events = await _eventStore.GetEventsAsync(
            worldId,
            fromTick: fromTick.Value,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        foreach (var evt in events)
        {
            await ProcessEventAsync(evt, cancellationToken).ConfigureAwait(false);
        }
    }

    private static int GetLayerIndex(string domainLayer)
    {
        if (string.IsNullOrWhiteSpace(domainLayer))
        {
            return int.MaxValue;
        }

        var index = Array.IndexOf(LayerOrder, domainLayer);
        return index >= 0 ? index : int.MaxValue;
    }

    private async Task EvaluateSnapshotAsync(WorldEvent evt, CancellationToken cancellationToken)
    {
        if (_snapshotPolicy is null || _snapshotService is null)
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var now = DateTimeOffset.UtcNow;

        if (!_snapshotTracking.TryGetValue(evt.WorldId, out var state))
        {
            state = new SnapshotTrackingState
            {
                LastSnapshotTick = CanonicalTick.FromLong(0),
                LastSnapshotTime = now,
                EventsSinceLastSnapshot = 0
            };
        }

        state.EventsSinceLastSnapshot++;

        var context = new SnapshotContext
        {
            EventsSinceLastSnapshot = state.EventsSinceLastSnapshot,
            LastSnapshotTick = state.LastSnapshotTick,
            TimeSinceLastSnapshot = now - state.LastSnapshotTime
        };

        if (_snapshotPolicy.ShouldSnapshot(evt, context))
        {
            var targetTick = CanonicalTick.FromLong(evt.Tick);

            await _snapshotService
                .CreateSnapshotAsync(evt.WorldId, targetTick, cancellationToken)
                .ConfigureAwait(false);

            state.LastSnapshotTick = targetTick;
            state.LastSnapshotTime = now;
            state.EventsSinceLastSnapshot = 0;
        }

        _snapshotTracking[evt.WorldId] = state;
    }
}
