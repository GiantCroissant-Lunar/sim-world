using SimWorld.Culture.Abstractions;
using SimWorld.Culture.Services;
using CultureModel = SimWorld.Culture.Abstractions.Culture;

namespace SimWorld.Culture.Services;

public sealed class Service : IService
{
    private readonly ICultureRepository _cultureRepository;

    public Service(ICultureRepository cultureRepository)
    {
        _cultureRepository = cultureRepository ?? throw new ArgumentNullException(nameof(cultureRepository));
    }

    public async Task<CultureModel?> GetByIdAsync(string cultureId, CancellationToken ct = default)
    {
        return await _cultureRepository.GetAsync(cultureId, ct);
    }

    public async IAsyncEnumerable<CultureModel> GetAllAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var cultures = await _cultureRepository.GetAllAsync(ct);
        foreach (var culture in cultures)
        {
            ct.ThrowIfCancellationRequested();
            yield return culture;
        }
    }

    public async IAsyncEnumerable<CultureModel> GetByRegionAsync(
        string regionId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var cultures = await _cultureRepository.GetByRegionAsync(regionId, ct);
        foreach (var culture in cultures)
        {
            ct.ThrowIfCancellationRequested();
            yield return culture;
        }
    }

    public async IAsyncEnumerable<CultureModel> GetByLanguageAsync(
        string languageId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var cultures = await _cultureRepository.GetByLanguageAsync(languageId, ct);
        foreach (var culture in cultures)
        {
            ct.ThrowIfCancellationRequested();
            yield return culture;
        }
    }

    public async IAsyncEnumerable<CultureModel> GetByTechLevelAsync(
        TechLevel techLevel,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var cultures = await _cultureRepository.GetAllAsync(ct);
        foreach (var culture in cultures.Where(c => c.TechLevel == techLevel))
        {
            ct.ThrowIfCancellationRequested();
            yield return culture;
        }
    }

    public async IAsyncEnumerable<CultureModel> GetDescendantsAsync(
        string parentCultureId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var cultures = await _cultureRepository.GetAllAsync(ct);
        foreach (var culture in cultures.Where(c => c.ParentCultureId == parentCultureId))
        {
            ct.ThrowIfCancellationRequested();
            yield return culture;
        }
    }

    public async Task<IReadOnlyList<CultureModel>> GetAncestryAsync(
        string cultureId,
        int maxDepth = 10,
        CancellationToken ct = default)
    {
        return await _cultureRepository.GetAncestryAsync(cultureId, maxDepth, ct);
    }

    public async Task<CultureModel> CreateCultureAsync(
        string name,
        string languageId,
        string primaryRegionId,
        TechLevel techLevel,
        string? parentCultureId = null,
        IEnumerable<CulturalTrait>? traits = null,
        IDictionary<string, double>? values = null,
        CancellationToken ct = default)
    {
        var currentTick = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); // TODO: Get from time service

        var culture = new CultureModel
        {
            Id = $"culture_{Guid.NewGuid():N}",
            Name = name,
            LanguageId = languageId,
            PrimaryRegionId = primaryRegionId,
            TechLevel = techLevel,
            ParentCultureId = parentCultureId,
            BranchTick = currentTick,
            FoundedTick = currentTick,
            Traits = traits?.ToList() ?? new List<CulturalTrait>(),
            Values = values != null ? new Dictionary<string, double>(values) : new Dictionary<string, double>(),
            PresentRegionIds = new List<string> { primaryRegionId },
            Stability = 1.0,
            Legitimacy = 1.0
        };

        return await _cultureRepository.CreateAsync(culture, ct);
    }

    public async Task<CultureModel> BranchCultureAsync(
        string parentCultureId,
        string newName,
        string newPrimaryRegionId,
        string? newLanguageId = null,
        CancellationToken ct = default)
    {
        var parent = await _cultureRepository.GetAsync(parentCultureId, ct);
        if (parent == null)
        {
            throw new InvalidOperationException($"Parent culture '{parentCultureId}' not found.");
        }

        var currentTick = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); // TODO: Get from time service

        var branched = new CultureModel
        {
            Id = $"culture_{Guid.NewGuid():N}",
            Name = newName,
            LanguageId = newLanguageId ?? parent.LanguageId,
            PrimaryRegionId = newPrimaryRegionId,
            TechLevel = parent.TechLevel,
            ParentCultureId = parentCultureId,
            BranchTick = currentTick,
            FoundedTick = currentTick,
            Traits = parent.Traits.ToList(),
            Values = new Dictionary<string, double>(parent.Values),
            PresentRegionIds = new List<string> { newPrimaryRegionId },
            Stability = 0.8, // New cultures start slightly less stable
            Legitimacy = 0.8
        };

        return await _cultureRepository.CreateAsync(branched, ct);
    }

    public async Task<CultureModel> AddTraitAsync(
        string cultureId,
        CulturalTrait trait,
        CancellationToken ct = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, ct);
        if (culture == null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        var traits = culture.Traits.ToList();
        traits.Add(trait);

        var updated = culture with { Traits = traits };
        await _cultureRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<CultureModel> RemoveTraitAsync(
        string cultureId,
        string traitId,
        CancellationToken ct = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, ct);
        if (culture == null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        var traits = culture.Traits.Where(t => t.Id != traitId).ToList();
        var updated = culture with { Traits = traits };
        await _cultureRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<CultureModel> UpdateTechLevelAsync(
        string cultureId,
        TechLevel newTechLevel,
        CancellationToken ct = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, ct);
        if (culture == null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        var updated = culture with { TechLevel = newTechLevel };
        await _cultureRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<CultureModel> ExpandToRegionAsync(
        string cultureId,
        string regionId,
        CancellationToken ct = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, ct);
        if (culture == null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        if (culture.PresentRegionIds.Contains(regionId))
        {
            return culture; // Already present
        }

        var regions = culture.PresentRegionIds.ToList();
        regions.Add(regionId);

        var updated = culture with { PresentRegionIds = regions };
        await _cultureRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<CultureModel> WithdrawFromRegionAsync(
        string cultureId,
        string regionId,
        CancellationToken ct = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, ct);
        if (culture == null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        if (regionId == culture.PrimaryRegionId)
        {
            throw new InvalidOperationException("Cannot withdraw from primary region.");
        }

        var regions = culture.PresentRegionIds.Where(r => r != regionId).ToList();
        var updated = culture with { PresentRegionIds = regions };
        await _cultureRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<CultureModel> UpdateStabilityAsync(
        string cultureId,
        double newStability,
        CancellationToken ct = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, ct);
        if (culture == null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        var clampedStability = Math.Clamp(newStability, 0.0, 1.0);
        var updated = culture with { Stability = clampedStability };
        await _cultureRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<CultureModel> EndCultureAsync(
        string cultureId,
        string? successorCultureId = null,
        CancellationToken ct = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, ct);
        if (culture == null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        var currentTick = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); // TODO: Get from time service
        var updated = culture with { EndTick = currentTick };
        await _cultureRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<int> CountAsync(CancellationToken ct = default)
    {
        var cultures = await _cultureRepository.GetAllAsync(ct);
        return cultures.Count;
    }

    public async Task<int> CountByTechLevelAsync(TechLevel techLevel, CancellationToken ct = default)
    {
        var cultures = await _cultureRepository.GetAllAsync(ct);
        return cultures.Count(c => c.TechLevel == techLevel);
    }
}
