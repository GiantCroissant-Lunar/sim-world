using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Hydrology.Projectors;

/// <summary>
/// Abstraction for reading materialized hydrology region state from the
/// projection store.
/// </summary>
public interface IHydrologyProjectionReader
{
    /// <summary>
    /// Gets the latest materialized hydrology state for a region at or
    /// before the specified tick.
    /// </summary>
    Task<MaterializedHydrologyRegionState?> GetLatestRegionStateAsync(
        string worldId,
        string regionId,
        long tick,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the latest materialized hydrology state for all regions in a
    /// world at or before the specified tick.
    /// </summary>
    Task<IReadOnlyList<MaterializedHydrologyRegionState>> GetLatestRegionStatesAsync(
        string worldId,
        long tick,
        CancellationToken cancellationToken = default);
}
