using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Hydrology.Abstractions;

namespace SimWorld.Abstractions;

/// <summary>
/// Defines the contract for persisting and retrieving hydrology-related records.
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
