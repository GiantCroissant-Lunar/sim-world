using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions.Culture;

/// <summary>
/// Repository for managing culture entities.
/// </summary>
public interface ICultureRepository
{
    /// <summary>
    /// Gets a culture by its ID.
    /// </summary>
    Task<Culture?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets cultures present in a specific region.
    /// </summary>
    Task<IReadOnlyList<Culture>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets cultures that speak a specific language.
    /// </summary>
    Task<IReadOnlyList<Culture>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the ancestry chain for a culture.
    /// </summary>
    Task<IReadOnlyList<Culture>> GetAncestryAsync(string cultureId, int maxDepth = 5, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new culture.
    /// </summary>
    Task<Culture> CreateAsync(Culture culture, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing culture.
    /// </summary>
    Task UpdateAsync(Culture culture, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all cultures.
    /// </summary>
    Task<IReadOnlyList<Culture>> GetAllAsync(CancellationToken cancellationToken = default);
}
