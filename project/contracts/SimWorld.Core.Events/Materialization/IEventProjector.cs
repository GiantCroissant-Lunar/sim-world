using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;

namespace SimWorld.Core.Events.Materialization;

/// <summary>
/// A projector that transforms <see cref="WorldEvent"/> instances into
/// materialized world state for a specific domain layer.
/// </summary>
public interface IEventProjector
{
    /// <summary>
    /// Gets the event types this projector is responsible for.
    /// </summary>
    IReadOnlySet<string> HandledEventTypes { get; }

    /// <summary>
    /// Gets the domain layer this projector operates on
    /// (for example, "World", "Geology", "Settlement").
    /// </summary>
    string DomainLayer { get; }

    /// <summary>
    /// Applies a single world event to update materialized state.
    /// </summary>
    /// <param name="evt">The event to apply.</param>
    /// <param name="context">Projection context providing state access.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task ApplyAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rebuilds all materialized state for this projector from a sequence of events.
    /// </summary>
    /// <param name="events">Events to replay in tick order.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task RebuildAsync(
        IAsyncEnumerable<WorldEvent> events,
        CancellationToken cancellationToken = default);
}
