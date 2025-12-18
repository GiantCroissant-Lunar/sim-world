using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions.Models;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Language.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<LanguageModel?> GetLanguageByIdAsync(string languageId, CancellationToken ct = default) =>
        Inner.GetLanguageByIdAsync(languageId, ct);

    public IAsyncEnumerable<LanguageModel> GetLanguagesByFamilyAsync(string family, CancellationToken ct = default) =>
        Inner.GetLanguagesByFamilyAsync(family, ct);

    public IAsyncEnumerable<LanguageModel> GetAllLanguagesAsync(CancellationToken ct = default) =>
        Inner.GetAllLanguagesAsync(ct);

    public IAsyncEnumerable<LanguageModel> GetLivingLanguagesAsync(CancellationToken ct = default) =>
        Inner.GetLivingLanguagesAsync(ct);

    public IAsyncEnumerable<LanguageModel> GetDescendantLanguagesAsync(string parentLanguageId, CancellationToken ct = default) =>
        Inner.GetDescendantLanguagesAsync(parentLanguageId, ct);

    public Task<Lexeme?> GetLexemeByIdAsync(string lexemeId, CancellationToken ct = default) =>
        Inner.GetLexemeByIdAsync(lexemeId, ct);

    public IAsyncEnumerable<Lexeme> GetLexemesByLanguageAsync(string languageId, CancellationToken ct = default) =>
        Inner.GetLexemesByLanguageAsync(languageId, ct);

    public IAsyncEnumerable<Lexeme> GetLexemesBySemanticFieldAsync(
        string languageId,
        SemanticField field,
        CancellationToken ct = default) =>
        Inner.GetLexemesBySemanticFieldAsync(languageId, field, ct);

    public Task<IReadOnlyList<Lexeme>> GetEtymologyChainAsync(string lexemeId, int maxDepth = 10, CancellationToken ct = default) =>
        Inner.GetEtymologyChainAsync(lexemeId, maxDepth, ct);

    public Task<LanguageModel> CreateLanguageAsync(
        string name,
        string family,
        string? parentLanguageId,
        PhonemeInventory phonemes,
        IEnumerable<SyllableTemplate> syllableTemplates,
        string? cultureId = null,
        CancellationToken ct = default) =>
        Inner.CreateLanguageAsync(name, family, parentLanguageId, phonemes, syllableTemplates, cultureId, ct);

    public Task<LanguageModel> BranchLanguageAsync(
        string parentLanguageId,
        string newName,
        string newFamily,
        string? cultureId = null,
        CancellationToken ct = default) =>
        Inner.BranchLanguageAsync(parentLanguageId, newName, newFamily, cultureId, ct);

    public Task<Lexeme> CreateLexemeAsync(
        string languageId,
        string gloss,
        SemanticField semanticField,
        PartOfSpeech partOfSpeech,
        string abstractPhonology,
        string? etymologyId = null,
        CancellationToken ct = default) =>
        Inner.CreateLexemeAsync(languageId, gloss, semanticField, partOfSpeech, abstractPhonology, etymologyId, ct);

    public Task<Lexeme> CreateCompoundLexemeAsync(
        string languageId,
        string gloss,
        SemanticField semanticField,
        PartOfSpeech partOfSpeech,
        IEnumerable<string> componentLexemeIds,
        CancellationToken ct = default) =>
        Inner.CreateCompoundLexemeAsync(languageId, gloss, semanticField, partOfSpeech, componentLexemeIds, ct);

    public Task<IReadOnlyList<Lexeme>> ApplySoundChangeAsync(
        string languageId,
        SoundChangeRule rule,
        CancellationToken ct = default) =>
        Inner.ApplySoundChangeAsync(languageId, rule, ct);

    public Task<LanguageModel> UpdateLanguageStatusAsync(
        string languageId,
        LanguageStatus newStatus,
        CancellationToken ct = default) =>
        Inner.UpdateLanguageStatusAsync(languageId, newStatus, ct);

    public Task<int> CountLanguagesAsync(string? family = null, CancellationToken ct = default) =>
        Inner.CountLanguagesAsync(family, ct);

    public Task<int> CountLexemesAsync(string languageId, CancellationToken ct = default) =>
        Inner.CountLexemesAsync(languageId, ct);
}
