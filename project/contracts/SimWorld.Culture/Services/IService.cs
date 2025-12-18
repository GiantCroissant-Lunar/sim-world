using SimWorld.Culture.Abstractions;
using CultureModel = SimWorld.Culture.Abstractions.Culture;

namespace SimWorld.Culture.Services;

[global::Plate.SCG.Resilience.Decorator.Attributes.Resilient("simworld.culture.service")]
public interface IService
{
    Task<CultureModel?> GetByIdAsync(string cultureId, CancellationToken ct = default);

    IAsyncEnumerable<CultureModel> GetAllAsync(CancellationToken ct = default);

    IAsyncEnumerable<CultureModel> GetByRegionAsync(string regionId, CancellationToken ct = default);

    IAsyncEnumerable<CultureModel> GetByLanguageAsync(string languageId, CancellationToken ct = default);

    IAsyncEnumerable<CultureModel> GetByTechLevelAsync(TechLevel techLevel, CancellationToken ct = default);

    IAsyncEnumerable<CultureModel> GetDescendantsAsync(string parentCultureId, CancellationToken ct = default);

    Task<IReadOnlyList<CultureModel>> GetAncestryAsync(string cultureId, int maxDepth = 10, CancellationToken ct = default);

    Task<CultureModel> CreateCultureAsync(
        string name,
        string languageId,
        string primaryRegionId,
        TechLevel techLevel,
        string? parentCultureId = null,
        IEnumerable<CulturalTrait>? traits = null,
        IDictionary<string, double>? values = null,
        CancellationToken ct = default);

    Task<CultureModel> BranchCultureAsync(
        string parentCultureId,
        string newName,
        string newPrimaryRegionId,
        string? newLanguageId = null,
        CancellationToken ct = default);

    Task<CultureModel> AddTraitAsync(
        string cultureId,
        CulturalTrait trait,
        CancellationToken ct = default);

    Task<CultureModel> RemoveTraitAsync(
        string cultureId,
        string traitId,
        CancellationToken ct = default);

    Task<CultureModel> UpdateTechLevelAsync(
        string cultureId,
        TechLevel newTechLevel,
        CancellationToken ct = default);

    Task<CultureModel> ExpandToRegionAsync(
        string cultureId,
        string regionId,
        CancellationToken ct = default);

    Task<CultureModel> WithdrawFromRegionAsync(
        string cultureId,
        string regionId,
        CancellationToken ct = default);

    Task<CultureModel> UpdateStabilityAsync(
        string cultureId,
        double newStability,
        CancellationToken ct = default);

    Task<CultureModel> EndCultureAsync(
        string cultureId,
        string? successorCultureId = null,
        CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountByTechLevelAsync(TechLevel techLevel, CancellationToken ct = default);
}
