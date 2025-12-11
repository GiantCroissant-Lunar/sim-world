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
internal sealed class ArangoGlyphDocument
{
    public const string CollectionName = "glyphs";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string LexemeId { get; set; } = string.Empty;

    public string ScriptId { get; set; } = string.Empty;

    public string Radical { get; set; } = string.Empty;

    public string? PhoneticComponent { get; set; }

    public List<string> Components { get; set; } = new();

    public string GlyphCode { get; set; } = string.Empty;

    public long StrokeCount { get; set; }

    public string Style { get; set; } = string.Empty;

    public string? SimplifiedFrom { get; set; }

    public long CreatedTick { get; set; }

    public string RadicalPosition { get; set; } = string.Empty;

    public List<ArangoGlyphVariant>? Variants { get; set; }
}

internal sealed class ArangoGlyphVariant
{
    public string GlyphCode { get; set; } = string.Empty;
    public string VariantType { get; set; } = string.Empty;
}

[CollectionProperty(CollectionName = CollectionName)]
internal sealed class ArangoGlyphEvolvesFromEdgeDocument
{
    public const string CollectionName = "glyph_evolves_from";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
    public string From { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
    public string To { get; set; } = string.Empty;
}

/// <summary>
/// ArangoDB implementation of <see cref="IGlyphRepository"/>.
/// </summary>
public sealed class ArangoGlyphRepository : IGlyphRepository
{
    private readonly ArangoDbContext _context;
    private readonly ILanguageModelMapper _mapper;

    private const string CollectionName = ArangoGlyphDocument.CollectionName;

    public ArangoGlyphRepository(ArangoDbContext context, ILanguageModelMapper mapper)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    private static ArangoGlyphDocument ToDocument(Glyph glyph, ILanguageModelMapper mapper)
    {
        if (glyph is null) throw new ArgumentNullException(nameof(glyph));

        var dto = mapper.ToDto(glyph);

        return new ArangoGlyphDocument
        {
            Key = dto.Id,
            Id = dto.Id,
            LexemeId = dto.LexemeId,
            ScriptId = dto.ScriptId,
            Radical = dto.Radical,
            PhoneticComponent = dto.PhoneticComponent,
            Components = (dto.Components ?? Array.Empty<string>()).ToList(),
            GlyphCode = dto.GlyphCode,
            StrokeCount = dto.StrokeCount,
            Style = dto.Style.ToString(),
            SimplifiedFrom = dto.SimplifiedFrom,
            CreatedTick = dto.CreatedTick,
            RadicalPosition = (dto.RadicalPosition ?? GeneratedLanguage.RadicalPosition.Left).ToString(),
            Variants = dto.Variants?.Select(v => new ArangoGlyphVariant
            {
                GlyphCode = v.GlyphCode ?? string.Empty,
                VariantType = (v.VariantType ?? GeneratedLanguage.VariantType.Regional).ToString()
            }).ToList()
        };
    }

    private static Glyph ToDomain(ArangoGlyphDocument document, ILanguageModelMapper mapper)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var style = Enum.TryParse<GeneratedLanguage.Style>(document.Style, out var s)
            ? s
            : GeneratedLanguage.Style.Regular;

        var radicalPosition = Enum.TryParse<GeneratedLanguage.RadicalPosition>(document.RadicalPosition, out var rp)
            ? rp
            : GeneratedLanguage.RadicalPosition.Left;

        var dto = new GeneratedLanguage.GlyphDto
        {
            Id = document.Id,
            LexemeId = document.LexemeId,
            ScriptId = document.ScriptId,
            Radical = document.Radical,
            PhoneticComponent = document.PhoneticComponent,
            Components = document.Components?.ToArray() ?? Array.Empty<string>(),
            GlyphCode = document.GlyphCode,
            StrokeCount = document.StrokeCount,
            Style = style,
            SimplifiedFrom = document.SimplifiedFrom,
            CreatedTick = document.CreatedTick,
            RadicalPosition = radicalPosition,
            Variants = document.Variants?
                .Select(v => new GeneratedLanguage.Variant
                {
                    GlyphCode = v.GlyphCode,
                    VariantType = Enum.TryParse<GeneratedLanguage.VariantType>(v.VariantType, out var vt)
                        ? vt
                        : GeneratedLanguage.VariantType.Regional
                })
                .ToArray()
        };

        return mapper.ToDomain(dto);
    }

    /// <inheritdoc />
    public Task<Glyph?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoGlyphDocument>()
                .FirstOrDefault(g => g.Id == id);

            return document is null ? null : ToDomain(document, _mapper);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Glyph>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
    {
        if (lexemeId is null) throw new ArgumentNullException(nameof(lexemeId));

        return Task.Run<IReadOnlyList<Glyph>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoGlyphDocument>()
                .Where(g => g.LexemeId == lexemeId)
                .ToList();

            return documents
                .Select(d => ToDomain(d, _mapper))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Glyph>> GetByScriptAsync(string scriptId, CancellationToken cancellationToken = default)
    {
        if (scriptId is null) throw new ArgumentNullException(nameof(scriptId));

        return Task.Run<IReadOnlyList<Glyph>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoGlyphDocument>()
                .Where(g => g.ScriptId == scriptId)
                .ToList();

            return documents
                .Select(d => ToDomain(d, _mapper))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Glyph> CreateAsync(Glyph glyph, CancellationToken cancellationToken = default)
    {
        if (glyph is null) throw new ArgumentNullException(nameof(glyph));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(glyph, _mapper);
            db.Insert<ArangoGlyphDocument>(document);

            if (!string.IsNullOrWhiteSpace(document.SimplifiedFrom))
            {
                var edge = new ArangoGlyphEvolvesFromEdgeDocument
                {
                    Key = Guid.NewGuid().ToString("N"),
                    From = $"{ArangoGlyphDocument.CollectionName}/{document.Id}",
                    To = $"{ArangoGlyphDocument.CollectionName}/{document.SimplifiedFrom}"
                };

                db.Insert<ArangoGlyphEvolvesFromEdgeDocument>(edge);
            }
            return glyph;
        }, cancellationToken);
    }
}
