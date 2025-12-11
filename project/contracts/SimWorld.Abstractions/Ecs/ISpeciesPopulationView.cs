namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Species population summary view, read by Eco and future Species worlds.
/// Provides read-only access to regional species populations and capacity.
/// </summary>
/// <remarks>
/// Per RFC-012 §5.3, shared read models provide cross-world access to
/// slowly-evolving domain layers. This view exposes species population
/// information per region, backed initially by Eco world ECS state and
/// later by a dedicated Species world.
/// </remarks>
public interface ISpeciesPopulationView
{
    /// <summary>
    /// Gets all species populations for a region.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Species populations for the region.</returns>
    Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForRegionAsync(
        string regionId,
        CancellationToken ct = default);

    /// <summary>
    /// Gets the population for a specific species in a region, if present.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="speciesId">The species identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The population view, or null if no matching entity exists.</returns>
    Task<SpeciesPopulationView?> GetPopulationAsync(
        string regionId,
        string speciesId,
        CancellationToken ct = default);

    /// <summary>
    /// Gets all populations for a given species across regions.
    /// </summary>
    /// <param name="speciesId">The species identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Species populations grouped by region.</returns>
    Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForSpeciesAsync(
        string speciesId,
        CancellationToken ct = default);
}

/// <summary>
/// View of a species population in a region.
/// </summary>
/// <param name="RegionId">Region identifier.</param>
/// <param name="SpeciesId">Species identifier.</param>
/// <param name="Population">Current population size.</param>
/// <param name="Capacity">Carrying capacity for this species in the region.</param>
public readonly record struct SpeciesPopulationView(
    string RegionId,
    string SpeciesId,
    long Population,
    long Capacity);
