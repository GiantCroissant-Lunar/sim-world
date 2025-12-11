using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Hydrology.Abstractions;

/// <summary>
/// Defines the contract for persisting and retrieving hydrology-related records.
/// Owned by the Hydrology domain to avoid cross-domain dependencies from SimWorld.Abstractions.
/// </summary>
public interface IHydrologyRepository
{
    /// <summary>
    /// Persists a river segment record.
    /// </summary>
    Task SaveRiverSegment(RiverSegment segment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a river segment by its identifier.
    /// </summary>
    Task<RiverSegment?> GetRiverSegmentById(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all river segments for a given river system.
    /// </summary>
    Task<IEnumerable<RiverSegment>> GetRiverSegmentsByRiverId(string riverId, CancellationToken cancellationToken = default);
}
