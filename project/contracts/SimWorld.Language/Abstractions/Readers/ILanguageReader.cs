using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Language.Abstractions.Readers;

/// <summary>
/// Read-only access to language data in the world.
/// </summary>
public interface ILanguageReader
{
    /// <summary>
    /// Get a language by ID.
    /// </summary>
    Task<LanguageModel?> GetByIdAsync(string languageId, CancellationToken ct = default);

    /// <summary>
    /// Get all living (non-extinct) languages.
    /// </summary>
    IAsyncEnumerable<LanguageModel> GetLivingLanguagesAsync(CancellationToken ct = default);

    /// <summary>
    /// Get all extinct languages.
    /// </summary>
    IAsyncEnumerable<LanguageModel> GetExtinctLanguagesAsync(CancellationToken ct = default);

    /// <summary>
    /// Get all languages descended from a proto-language.
    /// </summary>
    /// <param name="protoLanguageId">The proto-language ID.</param>
    /// <param name="maxDepth">Maximum generations to traverse (default 10).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<LanguageModel> GetDescendantsAsync(string protoLanguageId, int maxDepth = 10, CancellationToken ct = default);

    /// <summary>
    /// Get the ancestry chain of a language (parent, grandparent, etc.).
    /// </summary>
    /// <param name="languageId">The language to get ancestry for.</param>
    /// <param name="maxDepth">Maximum generations to traverse (default 10).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<LanguageModel> GetAncestryAsync(string languageId, int maxDepth = 10, CancellationToken ct = default);

    /// <summary>
    /// Get languages in a specific family.
    /// </summary>
    IAsyncEnumerable<LanguageModel> GetByFamilyAsync(string familyId, CancellationToken ct = default);

    /// <summary>
    /// Get languages spoken in a specific region.
    /// </summary>
    IAsyncEnumerable<LanguageModel> GetByRegionAsync(string regionId, CancellationToken ct = default);

    /// <summary>
    /// Get lexemes for a language.
    /// </summary>
    IAsyncEnumerable<Lexeme> GetLexemesAsync(string languageId, CancellationToken ct = default);

    /// <summary>
    /// Get etymology chain for a lexeme.
    /// </summary>
    /// <param name="lexemeId">The lexeme to trace etymology for.</param>
    /// <param name="maxDepth">Maximum derivations to traverse (default 20).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<Lexeme> GetEtymologyAsync(string lexemeId, int maxDepth = 20, CancellationToken ct = default);

    /// <summary>
    /// Count total languages (optionally filtered by status).
    /// </summary>
    Task<int> CountAsync(bool? livingOnly = null, CancellationToken ct = default);
}
