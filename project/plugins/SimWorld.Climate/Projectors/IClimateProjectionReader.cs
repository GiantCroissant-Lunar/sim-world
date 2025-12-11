using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Climate.Projectors;

public interface IClimateProjectionReader
{
    Task<MaterializedClimateState?> GetLatestStateAsync(
        string worldId,
        string regionId,
        long tick,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaterializedClimateState>> GetLatestStatesAsync(
        string worldId,
        long tick,
        CancellationToken cancellationToken = default);
}
