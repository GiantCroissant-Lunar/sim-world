using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Culture.Abstractions;
using CultureModel = SimWorld.Culture.Abstractions.Culture;

namespace SimWorld.Culture.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<CultureModel?> GetByIdAsync(string cultureId, CancellationToken ct = default) =>
        Inner.GetByIdAsync(cultureId, ct);

    public IAsyncEnumerable<CultureModel> GetAllAsync(CancellationToken ct = default) =>
        Inner.GetAllAsync(ct);

    public IAsyncEnumerable<CultureModel> GetByRegionAsync(string regionId, CancellationToken ct = default) =>
        Inner.GetByRegionAsync(regionId, ct);

    public IAsyncEnumerable<CultureModel> GetByLanguageAsync(string languageId, CancellationToken ct = default) =>
        Inner.GetByLanguageAsync(languageId, ct);

    public IAsyncEnumerable<CultureModel> GetByTechLevelAsync(TechLevel techLevel, CancellationToken ct = default) =>
        Inner.GetByTechLevelAsync(techLevel, ct);

    public IAsyncEnumerable<CultureModel> GetDescendantsAsync(string parentCultureId, CancellationToken ct = default) =>
        Inner.GetDescendantsAsync(parentCultureId, ct);

    public Task<IReadOnlyList<CultureModel>> GetAncestryAsync(
        string cultureId,
        int maxDepth = 10,
        CancellationToken ct = default) =>
        Inner.GetAncestryAsync(cultureId, maxDepth, ct);

    public Task<CultureModel> CreateCultureAsync(
        string name,
        string languageId,
        string primaryRegionId,
        TechLevel techLevel,
        string? parentCultureId = null,
        IEnumerable<CulturalTrait>? traits = null,
        IDictionary<string, double>? values = null,
        CancellationToken ct = default) =>
        Inner.CreateCultureAsync(name, languageId, primaryRegionId, techLevel, parentCultureId, traits, values, ct);

    public Task<CultureModel> BranchCultureAsync(
        string parentCultureId,
        string newName,
        string newPrimaryRegionId,
        string? newLanguageId = null,
        CancellationToken ct = default) =>
        Inner.BranchCultureAsync(parentCultureId, newName, newPrimaryRegionId, newLanguageId, ct);

    public Task<CultureModel> AddTraitAsync(
        string cultureId,
        CulturalTrait trait,
        CancellationToken ct = default) =>
        Inner.AddTraitAsync(cultureId, trait, ct);

    public Task<CultureModel> RemoveTraitAsync(
        string cultureId,
        string traitId,
        CancellationToken ct = default) =>
        Inner.RemoveTraitAsync(cultureId, traitId, ct);

    public Task<CultureModel> UpdateTechLevelAsync(
        string cultureId,
        TechLevel newTechLevel,
        CancellationToken ct = default) =>
        Inner.UpdateTechLevelAsync(cultureId, newTechLevel, ct);

    public Task<CultureModel> ExpandToRegionAsync(
        string cultureId,
        string regionId,
        CancellationToken ct = default) =>
        Inner.ExpandToRegionAsync(cultureId, regionId, ct);

    public Task<CultureModel> WithdrawFromRegionAsync(
        string cultureId,
        string regionId,
        CancellationToken ct = default) =>
        Inner.WithdrawFromRegionAsync(cultureId, regionId, ct);

    public Task<CultureModel> UpdateStabilityAsync(
        string cultureId,
        double newStability,
        CancellationToken ct = default) =>
        Inner.UpdateStabilityAsync(cultureId, newStability, ct);

    public Task<CultureModel> EndCultureAsync(
        string cultureId,
        string? successorCultureId = null,
        CancellationToken ct = default) =>
        Inner.EndCultureAsync(cultureId, successorCultureId, ct);

    public Task<int> CountAsync(CancellationToken ct = default) =>
        Inner.CountAsync(ct);

    public Task<int> CountByTechLevelAsync(TechLevel techLevel, CancellationToken ct = default) =>
        Inner.CountByTechLevelAsync(techLevel, ct);
}
