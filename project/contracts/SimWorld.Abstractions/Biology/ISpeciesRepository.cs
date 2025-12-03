using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions.Biology;

/// <summary>
/// Repository for managing species data.
/// </summary>
public interface ISpeciesRepository
{
    /// <summary>
    /// Get a species by ID.
    /// </summary>
    Task<Species?> GetAsync(string speciesId, CancellationToken ct = default);

    /// <summary>
    /// Get all species for a world.
    /// </summary>
    Task<IReadOnlyList<Species>> GetByWorldAsync(string worldId, CancellationToken ct = default);

    /// <summary>
    /// Get species by intelligence level.
    /// </summary>
    Task<IReadOnlyList<Species>> GetByIntelligenceAsync(IntelligenceLevel level, CancellationToken ct = default);

    /// <summary>
    /// Get species by habitat preference.
    /// </summary>
    Task<IReadOnlyList<Species>> GetByHabitatAsync(string habitatType, CancellationToken ct = default);

    /// <summary>
    /// Create a new species.
    /// </summary>
    Task CreateAsync(Species species, CancellationToken ct = default);

    /// <summary>
    /// Update an existing species.
    /// </summary>
    Task UpdateAsync(Species species, CancellationToken ct = default);

    /// <summary>
    /// Get all species in the repository.
    /// </summary>
    Task<IReadOnlyList<Species>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Count species by world.
    /// </summary>
    Task<int> CountByWorldAsync(string worldId, CancellationToken ct = default);
}
