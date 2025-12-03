using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LanguageModel = SimWorld.Abstractions.Language.Models.Language;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Repository contract for language aggregates.
/// </summary>
public interface ILanguageRepository
{
    Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LanguageModel>> GetByFamilyAsync(string family, CancellationToken cancellationToken = default);

    Task<LanguageModel> CreateAsync(LanguageModel language, CancellationToken cancellationToken = default);

    Task UpdateAsync(LanguageModel language, CancellationToken cancellationToken = default);
}
