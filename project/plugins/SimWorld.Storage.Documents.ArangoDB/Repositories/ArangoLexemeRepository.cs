using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using GeneratedLanguage = SimWorld.Abstractions.Generated;

namespace SimWorld.Storage.ArangoDB.Repositories;

[CollectionProperty(CollectionName = CollectionName)]
internal sealed class ArangoLexemeDocument
{
    public const string CollectionName = "lexemes";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string LanguageId { get; set; } = string.Empty;

    public string Gloss { get; set; } = string.Empty;

    public string SemanticField { get; set; } = string.Empty;

    public string PartOfSpeech { get; set; } = string.Empty;

    public string AbstractPhonology { get; set; } = string.Empty;

    public string? EtymologyId { get; set; }

    public List<string>? CompoundComponents { get; set; }

    public long CreatedTick { get; set; }

    public List<string> DerivationHistory { get; set; } = new();

    public List<string> OrthFormIds { get; set; } = new();

    public List<string> GlyphIds { get; set; } = new();
}

[CollectionProperty(CollectionName = CollectionName)]
internal sealed class ArangoLexemeDerivesFromEdgeDocument
{
    public const string CollectionName = "lexeme_derives_from";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
    public string From { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
    public string To { get; set; } = string.Empty;
}

/// <summary>
/// ArangoDB implementation of <see cref="ILexemeRepository"/>.
/// </summary>
public sealed class ArangoLexemeRepository : ILexemeRepository
{
    private readonly ArangoDbContext _context;
    private readonly ILanguageModelMapper _mapper;

    private const string CollectionName = ArangoLexemeDocument.CollectionName;

    public ArangoLexemeRepository(ArangoDbContext context, ILanguageModelMapper mapper)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    private static ArangoLexemeDocument ToDocument(Lexeme lexeme, ILanguageModelMapper mapper)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));

        var dto = mapper.ToDto(lexeme);

        return new ArangoLexemeDocument
        {
            Key = dto.Id,
            Id = dto.Id,
            LanguageId = dto.LanguageId,
            Gloss = dto.Gloss,
            SemanticField = dto.SemanticField.ToString(),
            PartOfSpeech = dto.PartOfSpeech.ToString(),
            AbstractPhonology = dto.AbstractPhonology,
            EtymologyId = dto.EtymologyId,
            CompoundComponents = dto.CompoundComponents?.ToList(),
            CreatedTick = dto.CreatedTick,
            DerivationHistory = (dto.DerivationHistory ?? Array.Empty<string>()).ToList(),
            OrthFormIds = (dto.OrthFormIds ?? Array.Empty<string>()).ToList(),
            GlyphIds = (dto.GlyphIds ?? Array.Empty<string>()).ToList()
        };
    }

    private static Lexeme ToDomain(ArangoLexemeDocument document, ILanguageModelMapper mapper)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var semanticField = Enum.TryParse<GeneratedLanguage.SemanticField>(document.SemanticField, out var sf)
            ? sf
            : GeneratedLanguage.SemanticField.Abstract;

        var partOfSpeech = Enum.TryParse<GeneratedLanguage.PartOfSpeech>(document.PartOfSpeech, out var pos)
            ? pos
            : GeneratedLanguage.PartOfSpeech.Noun;

        var dto = new GeneratedLanguage.LexemeDto
        {
            Id = document.Id,
            LanguageId = document.LanguageId,
            Gloss = document.Gloss,
            SemanticField = semanticField,
            PartOfSpeech = partOfSpeech,
            AbstractPhonology = document.AbstractPhonology,
            EtymologyId = document.EtymologyId,
            CompoundComponents = document.CompoundComponents?.ToArray(),
            CreatedTick = document.CreatedTick,
            DerivationHistory = document.DerivationHistory?.ToArray() ?? Array.Empty<string>(),
            OrthFormIds = document.OrthFormIds?.ToArray() ?? Array.Empty<string>(),
            GlyphIds = document.GlyphIds?.ToArray() ?? Array.Empty<string>()
        };

        return mapper.ToDomain(dto);
    }

    /// <inheritdoc />
    public Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoLexemeDocument>()
                .FirstOrDefault(l => l.Id == id);

            return document is null ? null : ToDomain(document, _mapper);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
    {
        if (languageId is null) throw new ArgumentNullException(nameof(languageId));

        return Task.Run<IReadOnlyList<Lexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoLexemeDocument>()
                .Where(l => l.LanguageId == languageId)
                .ToList();

            return documents
                .Select(d => ToDomain(d, _mapper))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(lexeme, _mapper);
            db.Insert<ArangoLexemeDocument>(document);

            // Create etymology edge when this lexeme derives from another.
            if (!string.IsNullOrWhiteSpace(document.EtymologyId))
            {
                var edge = new ArangoLexemeDerivesFromEdgeDocument
                {
                    Key = Guid.NewGuid().ToString("N"),
                    From = $"{ArangoLexemeDocument.CollectionName}/{document.Id}",
                    To = $"{ArangoLexemeDocument.CollectionName}/{document.EtymologyId}"
                };

                db.Insert<ArangoLexemeDerivesFromEdgeDocument>(edge);
            }
            return lexeme;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(lexeme, _mapper);
            db.UpdateById<ArangoLexemeDocument>(document.Key, document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes, CancellationToken cancellationToken = default)
    {
        if (lexemes is null) throw new ArgumentNullException(nameof(lexemes));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            foreach (var lexeme in lexemes)
            {
                var document = ToDocument(lexeme, _mapper);
                db.UpdateById<ArangoLexemeDocument>(document.Key, document);
            }
        }, cancellationToken);
    }
}
