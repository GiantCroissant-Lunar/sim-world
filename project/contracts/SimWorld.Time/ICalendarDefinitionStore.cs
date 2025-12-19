using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time;

/// <summary>
/// Abstraction over storage for <see cref="CalendarDefinition"/> instances.
/// Implementations may persist definitions in different backing stores
/// (e.g., ArangoDB) while exposing a common query surface to higher-level
/// services such as <c>CalendarService</c>.
/// </summary>
public interface ICalendarDefinitionStore
{
    /// <summary>
    /// Gets a calendar definition by its identifier.
    /// </summary>
    /// <param name="id">Calendar identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matching definition, or <c>null</c> when not found.</returns>
    Task<CalendarDefinition?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets calendar definitions that are active at the specified canonical tick.
    /// </summary>
    /// <param name="tick">Canonical tick to query.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Definitions whose <see cref="CalendarDefinition.OriginTick"/> is less than or equal to <paramref name="tick"/>.</returns>
    Task<IReadOnlyList<CalendarDefinition>> GetActiveAtAsync(CanonicalTick tick, CancellationToken cancellationToken = default);
}
