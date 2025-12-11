using CultureModel = SimWorld.Culture.Abstractions.Culture;

namespace SimWorld.Culture.Abstractions.Readers;

/// <summary>
/// Read-only access to culture data in the world.
/// </summary>
public interface ICultureReader
{
    /// <summary>
    /// Get a culture by ID.
    /// </summary>
    Task<CultureModel?> GetByIdAsync(string cultureId, CancellationToken ct = default);

    /// <summary>
    /// Get all active (non-extinct) cultures.
    /// </summary>
    IAsyncEnumerable<CultureModel> GetActiveAsync(CancellationToken ct = default);

    /// <summary>
    /// Get all extinct cultures.
    /// </summary>
    IAsyncEnumerable<CultureModel> GetExtinctAsync(CancellationToken ct = default);

    /// <summary>
    /// Get all cultures descended from a parent culture.
    /// </summary>
    /// <param name="parentCultureId">The parent culture ID.</param>
    /// <param name="maxDepth">Maximum generations to traverse (default 10).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<CultureModel> GetDescendantsAsync(string parentCultureId, int maxDepth = 10, CancellationToken ct = default);

    /// <summary>
    /// Get the ancestry chain of a culture (parent, grandparent, etc.).
    /// </summary>
    /// <param name="cultureId">The culture to get ancestry for.</param>
    /// <param name="maxDepth">Maximum generations to traverse (default 10).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<CultureModel> GetAncestryAsync(string cultureId, int maxDepth = 10, CancellationToken ct = default);

    /// <summary>
    /// Get cultures present in a specific region.
    /// </summary>
    IAsyncEnumerable<CultureModel> GetByRegionAsync(string regionId, CancellationToken ct = default);

    /// <summary>
    /// Get cultures with a specific trait.
    /// </summary>
    IAsyncEnumerable<CultureModel> GetByTraitAsync(string trait, CancellationToken ct = default);

    /// <summary>
    /// Get cultures that speak a specific language.
    /// </summary>
    IAsyncEnumerable<CultureModel> GetByLanguageAsync(string languageId, CancellationToken ct = default);

    /// <summary>
    /// Count total cultures (optionally filtered by status).
    /// </summary>
    Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default);
}
