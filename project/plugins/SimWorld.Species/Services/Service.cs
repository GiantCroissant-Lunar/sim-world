using SimWorld.Abstractions.Ecs;
using SimWorld.Abstractions.Readers;

namespace SimWorld.Species.Services;

public sealed class Service : IService
{
    private readonly ISpeciesReader _speciesReader;
    private readonly ISpeciesPopulationView _populationView;

    public Service(ISpeciesReader speciesReader, ISpeciesPopulationView populationView)
    {
        _speciesReader = speciesReader ?? throw new ArgumentNullException(nameof(speciesReader));
        _populationView = populationView ?? throw new ArgumentNullException(nameof(populationView));
    }

    public Task<SimWorld.Abstractions.Biology.Species?> GetByIdAsync(string speciesId, CancellationToken ct = default)
    {
        return _speciesReader.GetByIdAsync(speciesId, ct);
    }

    public IAsyncEnumerable<SimWorld.Abstractions.Biology.Species> GetExtantSpeciesAsync(CancellationToken ct = default)
    {
        return _speciesReader.GetExtantSpeciesAsync(ct);
    }

    public IAsyncEnumerable<SimWorld.Abstractions.Biology.Species> GetExtinctSpeciesAsync(CancellationToken ct = default)
    {
        return _speciesReader.GetExtinctSpeciesAsync(ct);
    }

    public IAsyncEnumerable<SimWorld.Abstractions.Biology.Species> GetDescendantsAsync(string ancestorId, int maxDepth = 10, CancellationToken ct = default)
    {
        return _speciesReader.GetDescendantsAsync(ancestorId, maxDepth, ct);
    }

    public IAsyncEnumerable<SimWorld.Abstractions.Biology.Species> GetAncestryAsync(string speciesId, int maxDepth = 10, CancellationToken ct = default)
    {
        return _speciesReader.GetAncestryAsync(speciesId, maxDepth, ct);
    }

    public IAsyncEnumerable<SimWorld.Abstractions.Biology.Species> GetByHabitatAsync(string habitat, CancellationToken ct = default)
    {
        return _speciesReader.GetByHabitatAsync(habitat, ct);
    }

    public IAsyncEnumerable<SimWorld.Abstractions.Biology.Species> GetIntelligentSpeciesAsync(CancellationToken ct = default)
    {
        return _speciesReader.GetIntelligentSpeciesAsync(ct);
    }

    public Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default)
    {
        return _speciesReader.CountAsync(extantOnly, ct);
    }

    public Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForRegionAsync(
        string regionId,
        CancellationToken ct = default)
    {
        return _populationView.GetPopulationsForRegionAsync(regionId, ct);
    }

    public Task<SpeciesPopulationView?> GetPopulationAsync(
        string regionId,
        string speciesId,
        CancellationToken ct = default)
    {
        return _populationView.GetPopulationAsync(regionId, speciesId, ct);
    }

    public Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForSpeciesAsync(
        string speciesId,
        CancellationToken ct = default)
    {
        return _populationView.GetPopulationsForSpeciesAsync(speciesId, ct);
    }
}
