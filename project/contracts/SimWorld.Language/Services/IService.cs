using SimWorld.Language.Abstractions.Models;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using Plate.SCG.Resilience.Decorator.Attributes;

namespace SimWorld.Language.Services;

[Resilient("simworld.language.service")]
public interface IService
{
    Task<LanguageModel?> GetLanguageByIdAsync(string languageId, CancellationToken ct = default);

    IAsyncEnumerable<LanguageModel> GetLanguagesByFamilyAsync(string family, CancellationToken ct = default);

    IAsyncEnumerable<LanguageModel> GetAllLanguagesAsync(CancellationToken ct = default);

    IAsyncEnumerable<LanguageModel> GetLivingLanguagesAsync(CancellationToken ct = default);

    IAsyncEnumerable<LanguageModel> GetDescendantLanguagesAsync(string parentLanguageId, CancellationToken ct = default);

    Task<Lexeme?> GetLexemeByIdAsync(string lexemeId, CancellationToken ct = default);

    IAsyncEnumerable<Lexeme> GetLexemesByLanguageAsync(string languageId, CancellationToken ct = default);

    IAsyncEnumerable<Lexeme> GetLexemesBySemanticFieldAsync(
        string languageId,
        SemanticField field,
        CancellationToken ct = default);

    Task<IReadOnlyList<Lexeme>> GetEtymologyChainAsync(string lexemeId, int maxDepth = 10, CancellationToken ct = default);

    Task<LanguageModel> CreateLanguageAsync(
        string name,
        string family,
        string? parentLanguageId,
        PhonemeInventory phonemes,
        IEnumerable<SyllableTemplate> syllableTemplates,
        string? cultureId = null,
        CancellationToken ct = default);

    Task<LanguageModel> BranchLanguageAsync(
        string parentLanguageId,
        string newName,
        string newFamily,
        string? cultureId = null,
        CancellationToken ct = default);

    Task<Lexeme> CreateLexemeAsync(
        string languageId,
        string gloss,
        SemanticField semanticField,
        PartOfSpeech partOfSpeech,
        string abstractPhonology,
        string? etymologyId = null,
        CancellationToken ct = default);

    Task<Lexeme> CreateCompoundLexemeAsync(
        string languageId,
        string gloss,
        SemanticField semanticField,
        PartOfSpeech partOfSpeech,
        IEnumerable<string> componentLexemeIds,
        CancellationToken ct = default);

    Task<IReadOnlyList<Lexeme>> ApplySoundChangeAsync(
        string languageId,
        SoundChangeRule rule,
        CancellationToken ct = default);

    Task<LanguageModel> UpdateLanguageStatusAsync(
        string languageId,
        LanguageStatus newStatus,
        CancellationToken ct = default);

    Task<int> CountLanguagesAsync(string? family = null, CancellationToken ct = default);

    Task<int> CountLexemesAsync(string languageId, CancellationToken ct = default);
}
