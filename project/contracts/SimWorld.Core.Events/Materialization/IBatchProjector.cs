using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;

namespace SimWorld.Core.Events.Materialization;

/// <summary>
/// Processes batches of <see cref="WorldEvent"/> instances for more efficient
/// materialization than per-event projection.
/// </summary>
public interface IBatchProjector
{
    /// <summary>
    /// Processes a batch of events using the specified projection context.
    /// Implementations should project events in a deterministic order
    /// (typically by tick, then recorded time) to preserve replay semantics.
    /// </summary>
    /// <param name="events">Events to project. May be empty but not <c>null</c>.</param>
    /// <param name="context">Projection context providing access to materialized state.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task ApplyBatchAsync(
        IReadOnlyList<WorldEvent> events,
        IProjectionContext context,
        CancellationToken cancellationToken = default);
}
