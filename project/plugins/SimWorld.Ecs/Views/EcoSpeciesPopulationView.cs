using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Arch.Core;
using Arch.Core.Extensions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Ecs.Components.Physical;
using SimWorld.Species.Ecs.Components;
using EcoWorldImpl = SimWorld.Ecs.Worlds.EcoWorld;

namespace SimWorld.Ecs.Views;

/// <summary>
/// Species population view backed by the Eco world ECS state.
/// </summary>
/// <remarks>
/// This is a thin adapter over the EcoWorld's Arch ECS world. It queries
/// entities that carry <see cref="RegionRef"/>, <see cref="SpeciesPopulation"/>
/// and <see cref="CarryingCapacity"/> components and projects them into
/// <see cref="SpeciesPopulationView"/> records.
///
/// In future, a dedicated Species world can provide an alternative
/// implementation of <see cref="ISpeciesPopulationView"/> without
/// callers needing to change.
/// </remarks>
public sealed class EcoSpeciesPopulationView : ISpeciesPopulationView
{
    private readonly EcoWorldImpl _ecoWorld;

    /// <summary>
    /// Initializes a new instance of the <see cref="EcoSpeciesPopulationView"/> class.
    /// </summary>
    /// <param name="ecoWorld">The ecological simulation world.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="ecoWorld"/> is null.</exception>
    public EcoSpeciesPopulationView(IEcoWorld ecoWorld)
    {
        if (ecoWorld is null)
        {
            throw new ArgumentNullException(nameof(ecoWorld));
        }

        // Current implementation requires the concrete EcoWorld type to access EcsWorld.
        _ecoWorld = ecoWorld as EcoWorldImpl
                    ?? throw new ArgumentException(
                        "EcoSpeciesPopulationView requires the concrete EcoWorld implementation.",
                        nameof(ecoWorld));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForRegionAsync(
        string regionId,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(regionId);

        var results = new List<SpeciesPopulationView>();
        var world = _ecoWorld.EcsWorld;

        var query = new QueryDescription().WithAll<RegionRef, SpeciesPopulation, CarryingCapacity>();

        world.Query(in query, (Entity entity, ref RegionRef regionRef, ref SpeciesPopulation pop, ref CarryingCapacity cap) =>
        {
            if (ct.IsCancellationRequested)
            {
                return;
            }

            if (!string.Equals(regionRef.RegionId, regionId, StringComparison.Ordinal))
            {
                return;
            }

            results.Add(new SpeciesPopulationView(regionRef.RegionId, pop.SpeciesId, pop.Population, cap.Capacity));
        });

        return Task.FromResult<IReadOnlyList<SpeciesPopulationView>>(results);
    }

    /// <inheritdoc />
    public async Task<SpeciesPopulationView?> GetPopulationAsync(
        string regionId,
        string speciesId,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(regionId);
        ArgumentException.ThrowIfNullOrEmpty(speciesId);

        var populations = await GetPopulationsForRegionAsync(regionId, ct).ConfigureAwait(false);

        foreach (var pop in populations)
        {
            if (ct.IsCancellationRequested)
            {
                break;
            }

            if (string.Equals(pop.SpeciesId, speciesId, StringComparison.Ordinal))
            {
                return pop;
            }
        }

        return null;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForSpeciesAsync(
        string speciesId,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(speciesId);

        var results = new List<SpeciesPopulationView>();
        var world = _ecoWorld.EcsWorld;

        var query = new QueryDescription().WithAll<RegionRef, SpeciesPopulation, CarryingCapacity>();

        world.Query(in query, (Entity entity, ref RegionRef regionRef, ref SpeciesPopulation pop, ref CarryingCapacity cap) =>
        {
            if (ct.IsCancellationRequested)
            {
                return;
            }

            if (!string.Equals(pop.SpeciesId, speciesId, StringComparison.Ordinal))
            {
                return;
            }

            results.Add(new SpeciesPopulationView(regionRef.RegionId, pop.SpeciesId, pop.Population, cap.Capacity));
        });

        return Task.FromResult<IReadOnlyList<SpeciesPopulationView>>(results);
    }
}
