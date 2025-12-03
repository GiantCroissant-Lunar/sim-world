using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Language;
using SimWorld.Abstractions.Language.Models;

namespace SimWorld.Core.Services;

/// <summary>
/// High-level query service for language UI scenarios.
/// Composes repository interfaces and <see cref="IEtymologyService"/> to provide
/// etymology chains, cognates, multi-script forms, and language family trees.
/// </summary>
public sealed class LanguageQueryService
{
    private readonly IEtymologyService _etymologyService;
    private readonly ILanguageRepository _languageRepository;
    private readonly ILexemeRepository _lexemeRepository;
    private readonly IOrthFormRepository _orthFormRepository;
    private readonly IGlyphRepository _glyphRepository;

    public LanguageQueryService(
        IEtymologyService etymologyService,
        ILanguageRepository languageRepository,
        ILexemeRepository lexemeRepository,
        IOrthFormRepository orthFormRepository,
        IGlyphRepository glyphRepository)
    {
        _etymologyService = etymologyService ?? throw new ArgumentNullException(nameof(etymologyService));
        _languageRepository = languageRepository ?? throw new ArgumentNullException(nameof(languageRepository));
        _lexemeRepository = lexemeRepository ?? throw new ArgumentNullException(nameof(lexemeRepository));
        _orthFormRepository = orthFormRepository ?? throw new ArgumentNullException(nameof(orthFormRepository));
        _glyphRepository = glyphRepository ?? throw new ArgumentNullException(nameof(glyphRepository));
    }

    /// <summary>
    /// Gets the full etymology chain for a lexeme as DTO entries ordered from the lexeme
    /// itself back toward its proto/root ancestors.
    /// </summary>
    public async Task<IReadOnlyList<EtymologyEntry>> GetEtymologyChainAsync(
        string lexemeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(lexemeId))
        {
            throw new ArgumentException("Lexeme ID cannot be null or whitespace.", nameof(lexemeId));
        }

        var chain = await _etymologyService.GetEtymologyChainAsync(lexemeId, cancellationToken)
            .ConfigureAwait(false);

        return chain
            .Select((lex, index) => new EtymologyEntry(
                LexemeId: lex.Id,
                LanguageId: lex.LanguageId,
                Gloss: lex.Gloss,
                AbstractPhonology: lex.AbstractPhonology,
                Depth: index))
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Finds cognates (lexemes sharing a common ancestor) for a given proto-lexeme or root.
    /// </summary>
    public async Task<IReadOnlyList<CognateEntry>> FindCognatesAsync(
        string protoLexemeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(protoLexemeId))
        {
            throw new ArgumentException("Proto lexeme ID cannot be null or whitespace.", nameof(protoLexemeId));
        }

        var cognates = await _etymologyService.FindCognatesAsync(protoLexemeId, cancellationToken)
            .ConfigureAwait(false);

        return cognates
            .Select(lex => new CognateEntry(
                LexemeId: lex.Id,
                LanguageId: lex.LanguageId,
                Gloss: lex.Gloss,
                AbstractPhonology: lex.AbstractPhonology))
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Gets all script-specific forms for a lexeme, including Latin-style orthographic forms
    /// and CJK-style glyphs.
    /// </summary>
    public async Task<MultiScriptFormsResult> GetMultiScriptFormsAsync(
        string lexemeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(lexemeId))
        {
            throw new ArgumentException("Lexeme ID cannot be null or whitespace.", nameof(lexemeId));
        }

        var lexeme = await _lexemeRepository.GetAsync(lexemeId, cancellationToken)
            .ConfigureAwait(false);

        if (lexeme is null)
        {
            throw new InvalidOperationException($"Lexeme '{lexemeId}' not found.");
        }

        var orthFormsTask = _orthFormRepository.GetByLexemeAsync(lexemeId, cancellationToken);
        var glyphsTask = _glyphRepository.GetByLexemeAsync(lexemeId, cancellationToken);

        await Task.WhenAll(orthFormsTask, glyphsTask).ConfigureAwait(false);

        return new MultiScriptFormsResult(
            Lexeme: lexeme,
            OrthForms: orthFormsTask.Result,
            Glyphs: glyphsTask.Result);
    }

    /// <summary>
    /// Gets the language family tree rooted at the specified language.
    /// The tree is built from all languages sharing the same family and using
    /// <c>ParentLanguageId</c> relationships.
    /// </summary>
    public async Task<LanguageTreeNode> GetLanguageFamilyTreeAsync(
        string languageId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(languageId))
        {
            throw new ArgumentException("Language ID cannot be null or whitespace.", nameof(languageId));
        }

        var root = await _languageRepository.GetAsync(languageId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Language '{languageId}' not found.");

        // Get all languages in the same family to construct a local tree.
        var familyLanguages = await _languageRepository.GetByFamilyAsync(root.Family, cancellationToken)
            .ConfigureAwait(false);

        var byId = familyLanguages.ToDictionary(l => l.Id, StringComparer.Ordinal);

        LanguageTreeNode BuildNode(string id)
        {
            if (!byId.TryGetValue(id, out var lang))
            {
                throw new InvalidOperationException($"Language '{id}' not found in family set.");
            }

            var children = familyLanguages
                .Where(l => string.Equals(l.ParentLanguageId, id, StringComparison.Ordinal))
                .Select(l => BuildNode(l.Id))
                .ToList()
                .AsReadOnly();

            return new LanguageTreeNode(
                LanguageId: lang.Id,
                Name: lang.Name,
                Family: lang.Family,
                ParentLanguageId: lang.ParentLanguageId,
                Children: children);
        }

        return BuildNode(root.Id);
    }
}

public sealed record EtymologyEntry(
    string LexemeId,
    string LanguageId,
    string Gloss,
    string AbstractPhonology,
    int Depth);

public sealed record CognateEntry(
    string LexemeId,
    string LanguageId,
    string Gloss,
    string AbstractPhonology);

public sealed record MultiScriptFormsResult(
    Lexeme Lexeme,
    IReadOnlyList<OrthForm> OrthForms,
    IReadOnlyList<Glyph> Glyphs);

public sealed record LanguageTreeNode(
    string LanguageId,
    string Name,
    string Family,
    string? ParentLanguageId,
    IReadOnlyList<LanguageTreeNode> Children);
