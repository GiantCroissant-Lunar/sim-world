using SpeciesModel = SimWorld.Abstractions.Biology.Species;
using SimWorld.Abstractions.Ecs;

namespace SimWorld.Species.Services;

public interface IService
{
    Task<SpeciesModel?> GetByIdAsync(string speciesId, CancellationToken ct = default);

    IAsyncEnumerable<SpeciesModel> GetExtantSpeciesAsync(CancellationToken ct = default);

    IAsyncEnumerable<SpeciesModel> GetExtinctSpeciesAsync(CancellationToken ct = default);

    IAsyncEnumerable<SpeciesModel> GetDescendantsAsync(string ancestorId, int maxDepth = 10, CancellationToken ct = default);

    IAsyncEnumerable<SpeciesModel> GetAncestryAsync(string speciesId, int maxDepth = 10, CancellationToken ct = default);

    IAsyncEnumerable<SpeciesModel> GetByHabitatAsync(string habitat, CancellationToken ct = default);

    IAsyncEnumerable<SpeciesModel> GetIntelligentSpeciesAsync(CancellationToken ct = default);

    Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default);

    Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForRegionAsync(
        string regionId,
        CancellationToken ct = default);

    Task<SpeciesPopulationView?> GetPopulationAsync(
        string regionId,
        string speciesId,
        CancellationToken ct = default);

    Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForSpeciesAsync(
        string speciesId,
        CancellationToken ct = default);
}
