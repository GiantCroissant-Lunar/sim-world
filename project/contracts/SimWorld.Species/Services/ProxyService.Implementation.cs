using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Ecs;
using SpeciesModel = SimWorld.Species.Abstractions.Species;

namespace SimWorld.Species.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<SpeciesModel?> GetByIdAsync(string speciesId, CancellationToken ct = default) =>
        Inner.GetByIdAsync(speciesId, ct);

    public IAsyncEnumerable<SpeciesModel> GetExtantSpeciesAsync(CancellationToken ct = default) =>
        Inner.GetExtantSpeciesAsync(ct);

    public IAsyncEnumerable<SpeciesModel> GetExtinctSpeciesAsync(CancellationToken ct = default) =>
        Inner.GetExtinctSpeciesAsync(ct);

    public IAsyncEnumerable<SpeciesModel> GetDescendantsAsync(string ancestorId, int maxDepth = 10, CancellationToken ct = default) =>
        Inner.GetDescendantsAsync(ancestorId, maxDepth, ct);

    public IAsyncEnumerable<SpeciesModel> GetAncestryAsync(string speciesId, int maxDepth = 10, CancellationToken ct = default) =>
        Inner.GetAncestryAsync(speciesId, maxDepth, ct);

    public IAsyncEnumerable<SpeciesModel> GetByHabitatAsync(string habitat, CancellationToken ct = default) =>
        Inner.GetByHabitatAsync(habitat, ct);

    public IAsyncEnumerable<SpeciesModel> GetIntelligentSpeciesAsync(CancellationToken ct = default) =>
        Inner.GetIntelligentSpeciesAsync(ct);

    public Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default) =>
        Inner.CountAsync(extantOnly, ct);

    public Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForRegionAsync(
        string regionId,
        CancellationToken ct = default) =>
        Inner.GetPopulationsForRegionAsync(regionId, ct);

    public Task<SpeciesPopulationView?> GetPopulationAsync(
        string regionId,
        string speciesId,
        CancellationToken ct = default) =>
        Inner.GetPopulationAsync(regionId, speciesId, ct);

    public Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForSpeciesAsync(
        string speciesId,
        CancellationToken ct = default) =>
        Inner.GetPopulationsForSpeciesAsync(speciesId, ct);
}
