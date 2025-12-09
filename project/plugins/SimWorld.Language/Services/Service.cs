using SimWorld.Abstractions.Language;
using SimWorld.Abstractions.Language.Models;
using SimWorld.Abstractions.Time;
using SimWorld.Language.Services;
using LanguageModel = SimWorld.Abstractions.Language.Models.Language;

namespace SimWorld.Language.Services;

public sealed class Service : IService
{
    private readonly ILanguageRepository _languageRepository;
    private readonly ILexemeRepository _lexemeRepository;
    private readonly ISoundChangeEngine _soundChangeEngine;

    public Service(
        ILanguageRepository languageRepository,
        ILexemeRepository lexemeRepository,
        ISoundChangeEngine soundChangeEngine)
    {
        _languageRepository = languageRepository ?? throw new ArgumentNullException(nameof(languageRepository));
        _lexemeRepository = lexemeRepository ?? throw new ArgumentNullException(nameof(lexemeRepository));
        _soundChangeEngine = soundChangeEngine ?? throw new ArgumentNullException(nameof(soundChangeEngine));
    }

    public async Task<LanguageModel?> GetLanguageByIdAsync(string languageId, CancellationToken ct = default)
    {
        return await _languageRepository.GetAsync(languageId, ct);
    }

    public async IAsyncEnumerable<LanguageModel> GetLanguagesByFamilyAsync(
        string family,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var languages = await _languageRepository.GetByFamilyAsync(family, ct);
        foreach (var language in languages)
        {
            ct.ThrowIfCancellationRequested();
            yield return language;
        }
    }

    public async IAsyncEnumerable<LanguageModel> GetAllLanguagesAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        // TODO: Implement - requires extending ILanguageRepository with GetAllAsync
        await Task.CompletedTask;
        yield break;
    }

    public async IAsyncEnumerable<LanguageModel> GetLivingLanguagesAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        // TODO: Implement - requires extending ILanguageRepository with status filtering
        await Task.CompletedTask;
        yield break;
    }

    public async IAsyncEnumerable<LanguageModel> GetDescendantLanguagesAsync(
        string parentLanguageId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        // TODO: Implement - requires extending ILanguageRepository with parent filtering
        await Task.CompletedTask;
        yield break;
    }

    public async Task<Lexeme?> GetLexemeByIdAsync(string lexemeId, CancellationToken ct = default)
    {
        return await _lexemeRepository.GetAsync(lexemeId, ct);
    }

    public async IAsyncEnumerable<Lexeme> GetLexemesByLanguageAsync(
        string languageId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var lexemes = await _lexemeRepository.GetByLanguageAsync(languageId, ct);
        foreach (var lexeme in lexemes)
        {
            ct.ThrowIfCancellationRequested();
            yield return lexeme;
        }
    }

    public async IAsyncEnumerable<Lexeme> GetLexemesBySemanticFieldAsync(
        string languageId,
        SemanticField field,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var lexemes = await _lexemeRepository.GetByLanguageAsync(languageId, ct);
        foreach (var lexeme in lexemes.Where(l => l.SemanticField == field))
        {
            ct.ThrowIfCancellationRequested();
            yield return lexeme;
        }
    }

    public async Task<IReadOnlyList<Lexeme>> GetEtymologyChainAsync(
        string lexemeId,
        int maxDepth = 10,
        CancellationToken ct = default)
    {
        var chain = new List<Lexeme>();
        var currentId = lexemeId;
        var depth = 0;

        while (currentId != null && depth < maxDepth)
        {
            ct.ThrowIfCancellationRequested();
            var lexeme = await _lexemeRepository.GetAsync(currentId, ct);
            if (lexeme == null) break;

            chain.Add(lexeme);
            currentId = lexeme.EtymologyId;
            depth++;
        }

        return chain;
    }

    public async Task<LanguageModel> CreateLanguageAsync(
        string name,
        string family,
        string? parentLanguageId,
        PhonemeInventory phonemes,
        IEnumerable<SyllableTemplate> syllableTemplates,
        string? cultureId = null,
        CancellationToken ct = default)
    {
        var language = new LanguageModel
        {
            Id = $"lang_{Guid.NewGuid():N}",
            Name = name,
            Family = family,
            ParentLanguageId = parentLanguageId,
            BranchTick = new CanonicalTick(0), // TODO: Get current tick from time service
            Phonemes = phonemes,
            SyllableTemplates = syllableTemplates.ToList(),
            CultureId = cultureId,
            Status = LanguageStatus.Living
        };

        return await _languageRepository.CreateAsync(language, ct);
    }

    public async Task<LanguageModel> BranchLanguageAsync(
        string parentLanguageId,
        string newName,
        string newFamily,
        string? cultureId = null,
        CancellationToken ct = default)
    {
        var parent = await _languageRepository.GetAsync(parentLanguageId, ct);
        if (parent == null)
        {
            throw new InvalidOperationException($"Parent language '{parentLanguageId}' not found.");
        }

        var branched = new LanguageModel
        {
            Id = $"lang_{Guid.NewGuid():N}",
            Name = newName,
            Family = newFamily,
            ParentLanguageId = parentLanguageId,
            BranchTick = new CanonicalTick(0), // TODO: Get current tick from time service
            Phonemes = parent.Phonemes,
            SyllableTemplates = parent.SyllableTemplates,
            CultureId = cultureId,
            Status = LanguageStatus.Living
        };

        return await _languageRepository.CreateAsync(branched, ct);
    }

    public async Task<Lexeme> CreateLexemeAsync(
        string languageId,
        string gloss,
        SemanticField semanticField,
        PartOfSpeech partOfSpeech,
        string abstractPhonology,
        string? etymologyId = null,
        CancellationToken ct = default)
    {
        var lexeme = new Lexeme
        {
            Id = $"lex_{Guid.NewGuid():N}",
            LanguageId = languageId,
            Gloss = gloss,
            SemanticField = semanticField,
            PartOfSpeech = partOfSpeech,
            AbstractPhonology = abstractPhonology,
            EtymologyId = etymologyId,
            CreatedTick = new CanonicalTick(0) // TODO: Get current tick from time service
        };

        return await _lexemeRepository.CreateAsync(lexeme, ct);
    }

    public async Task<Lexeme> CreateCompoundLexemeAsync(
        string languageId,
        string gloss,
        SemanticField semanticField,
        PartOfSpeech partOfSpeech,
        IEnumerable<string> componentLexemeIds,
        CancellationToken ct = default)
    {
        var components = componentLexemeIds.ToList();
        if (components.Count < 2)
        {
            throw new ArgumentException("Compound lexemes require at least 2 components.", nameof(componentLexemeIds));
        }

        // Concatenate abstract phonologies of components
        var phonologies = new List<string>();
        foreach (var componentId in components)
        {
            var component = await _lexemeRepository.GetAsync(componentId, ct);
            if (component != null)
            {
                phonologies.Add(component.AbstractPhonology);
            }
        }

        var lexeme = new Lexeme
        {
            Id = $"lex_{Guid.NewGuid():N}",
            LanguageId = languageId,
            Gloss = gloss,
            SemanticField = semanticField,
            PartOfSpeech = partOfSpeech,
            AbstractPhonology = string.Join("", phonologies),
            CompoundComponents = components,
            CreatedTick = new CanonicalTick(0) // TODO: Get current tick from time service
        };

        return await _lexemeRepository.CreateAsync(lexeme, ct);
    }

    public async Task<IReadOnlyList<Lexeme>> ApplySoundChangeAsync(
        string languageId,
        SoundChangeRule rule,
        CancellationToken ct = default)
    {
        var lexemes = await _lexemeRepository.GetByLanguageAsync(languageId, ct);
        var affected = new List<Lexeme>();

        foreach (var lexeme in lexemes)
        {
            ct.ThrowIfCancellationRequested();
            var newPhonology = _soundChangeEngine.Apply(lexeme.AbstractPhonology, rule);
            if (newPhonology != lexeme.AbstractPhonology)
            {
                var updated = lexeme with
                {
                    AbstractPhonology = newPhonology,
                    DerivationHistory = lexeme.DerivationHistory.Append(rule.Id).ToList()
                };
                affected.Add(updated);
            }
        }

        if (affected.Count > 0)
        {
            await _lexemeRepository.UpdateBatchAsync(affected, ct);
        }

        return affected;
    }

    public async Task<LanguageModel> UpdateLanguageStatusAsync(
        string languageId,
        LanguageStatus newStatus,
        CancellationToken ct = default)
    {
        var language = await _languageRepository.GetAsync(languageId, ct);
        if (language == null)
        {
            throw new InvalidOperationException($"Language '{languageId}' not found.");
        }

        var updated = language with { Status = newStatus };
        await _languageRepository.UpdateAsync(updated, ct);
        return updated;
    }

    public async Task<int> CountLanguagesAsync(string? family = null, CancellationToken ct = default)
    {
        if (family != null)
        {
            var languages = await _languageRepository.GetByFamilyAsync(family, ct);
            return languages.Count;
        }

        // TODO: Implement full count - requires extending ILanguageRepository
        return 0;
    }

    public async Task<int> CountLexemesAsync(string languageId, CancellationToken ct = default)
    {
        var lexemes = await _lexemeRepository.GetByLanguageAsync(languageId, ct);
        return lexemes.Count;
    }
}
