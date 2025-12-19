using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Time;

namespace SimWorld.Infrastructure.Materialization;

/// <summary>
/// Default implementation of <see cref="IBatchProjector"/> that projects
/// events in batches using registered <see cref="IEventProjector"/>
/// instances and optionally writes projection checkpoints.
/// </summary>
public sealed class BatchProjector : IBatchProjector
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

    private readonly IReadOnlyList<IEventProjector> _projectors;
    private readonly Func<ProjectionCheckpoint, CancellationToken, Task>? _checkpointWriter;

    /// <summary>
    /// Initializes a new instance of the <see cref="BatchProjector"/> class.
    /// </summary>
    /// <param name="projectors">Projectors that will handle events in the batch.</param>
    /// <param name="checkpointWriter">
    /// Optional delegate invoked after a batch is successfully projected to
    /// persist <see cref="ProjectionCheckpoint"/> instances.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="projectors"/> is <c>null</c>.</exception>
    public BatchProjector(
        IEnumerable<IEventProjector> projectors,
        Func<ProjectionCheckpoint, CancellationToken, Task>? checkpointWriter = null)
    {
        if (projectors is null) throw new ArgumentNullException(nameof(projectors));

        _projectors = projectors.ToArray();
        _checkpointWriter = checkpointWriter;
    }

    /// <inheritdoc />
    public async Task ApplyBatchAsync(
        IReadOnlyList<WorldEvent> events,
        IProjectionContext context,
        CancellationToken cancellationToken = default)
    {
        if (events is null) throw new ArgumentNullException(nameof(events));
        if (context is null) throw new ArgumentNullException(nameof(context));

        cancellationToken.ThrowIfCancellationRequested();

        if (events.Count == 0 || _projectors.Count == 0)
        {
            return;
        }

        // Ensure deterministic ordering within the batch.
        var orderedEvents = events
            .OrderBy(e => e.Tick)
            .ThenBy(e => e.RecordedAt)
            .ToList();

        // Track the last event processed per projector so callers can
        // checkpoint at batch granularity.
        Dictionary<IEventProjector, WorldEvent>? lastEventPerProjector =
            _checkpointWriter is null ? null : new();

        foreach (var evt in orderedEvents)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var applicableProjectors = _projectors
                .Where(p => p.HandledEventTypes.Contains(evt.EventType))
                .OrderBy(p => GetLayerIndex(p.DomainLayer))
                .ToList();

            foreach (var projector in applicableProjectors)
            {
                await projector.ApplyAsync(evt, context, cancellationToken).ConfigureAwait(false);

                if (lastEventPerProjector is not null)
                {
                    lastEventPerProjector[projector] = evt;
                }
            }
        }

        if (_checkpointWriter is not null && lastEventPerProjector is not null)
        {
            foreach (var kvp in lastEventPerProjector)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var projector = kvp.Key;
                var lastEvent = kvp.Value;

                var checkpoint = new ProjectionCheckpoint
                {
                    ProjectorId = projector.GetType().Name,
                    WorldId = lastEvent.WorldId,
                    LastProcessedTick = CanonicalTick.FromLong(lastEvent.Tick),
                    LastProcessedEventHash = lastEvent.Hash,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                await _checkpointWriter(checkpoint, cancellationToken).ConfigureAwait(false);
            }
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
}
