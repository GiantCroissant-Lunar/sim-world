using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Geology.Projectors;

public interface IGeologyProjectionReader
{
    Task<MaterializedGeologyRegionState?> GetLatestRegionStateAsync(
        string worldId,
        string regionId,
        long tick,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaterializedGeologyRegionState>> GetLatestRegionStatesAsync(
        string worldId,
        long tick,
        CancellationToken cancellationToken = default);
}
