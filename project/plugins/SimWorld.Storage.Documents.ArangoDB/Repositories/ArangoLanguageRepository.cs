using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using GeneratedLanguage = SimWorld.Abstractions.Generated;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// Storage-specific document representation for languages in ArangoDB.
/// </summary>
[CollectionProperty(CollectionName = LanguagesCollectionName)]
internal sealed class ArangoLanguageDocument
{
    public const string LanguagesCollectionName = "languages";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Family { get; set; } = string.Empty;

    public string? ParentLanguageId { get; set; }

    public long BranchTick { get; set; }

    public string? CultureId { get; set; }

    public ArangoPhonemeInventory Phonemes { get; set; } = new();

    public List<ArangoSyllableTemplate> SyllableTemplates { get; set; } = new();

    public List<string> LexemeIds { get; set; } = new();

    public List<string> ScriptIds { get; set; } = new();

    /// <summary>
    /// Stored language status as string (e.g., "Living", "Endangered").
    /// </summary>
    public string Status { get; set; } = string.Empty;
}

internal sealed class ArangoPhonemeInventory
{
    public string[] Consonants { get; set; } = Array.Empty<string>();
    public string[] Vowels { get; set; } = Array.Empty<string>();
    public string[] Diphthongs { get; set; } = Array.Empty<string>();
}

internal sealed class ArangoSyllableTemplate
{
    public string Pattern { get; set; } = string.Empty;
    public double Weight { get; set; }
}

/// <summary>
/// ArangoDB implementation of <see cref="ILanguageRepository"/>.
/// </summary>
public sealed class ArangoLanguageRepository : ILanguageRepository
{
    private readonly ArangoDbContext _context;
    private readonly ILanguageModelMapper _mapper;

    private const string CollectionName = ArangoLanguageDocument.LanguagesCollectionName;

    public ArangoLanguageRepository(ArangoDbContext context, ILanguageModelMapper mapper)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    private static ArangoLanguageDocument ToDocument(LanguageModel language, ILanguageModelMapper mapper)
    {
        if (language is null) throw new ArgumentNullException(nameof(language));

        var dto = mapper.ToDto(language);

        return new ArangoLanguageDocument
        {
            Key = dto.Id,
            Id = dto.Id,
            Name = dto.Name,
            Family = dto.Family,
            ParentLanguageId = dto.ParentLanguageId,
            BranchTick = dto.BranchTick,
            CultureId = dto.CultureId,
            Phonemes = new ArangoPhonemeInventory
            {
                Consonants = dto.Phonemes?.Consonants ?? Array.Empty<string>(),
                Vowels = dto.Phonemes?.Vowels ?? Array.Empty<string>(),
                Diphthongs = dto.Phonemes?.Diphthongs ?? Array.Empty<string>()
            },
            SyllableTemplates = (dto.SyllableTemplates ?? Array.Empty<GeneratedLanguage.Something>())
                .Select(s => new ArangoSyllableTemplate
                {
                    Pattern = s.Pattern,
                    Weight = s.Weight
                })
                .ToList(),
            LexemeIds = (dto.LexemeIds ?? Array.Empty<string>()).ToList(),
            ScriptIds = (dto.ScriptIds ?? Array.Empty<string>()).ToList(),
            Status = dto.Status.ToString()
        };
    }

    private static LanguageModel ToDomain(ArangoLanguageDocument document, ILanguageModelMapper mapper)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var status = Enum.TryParse<GeneratedLanguage.Status>(document.Status, out var parsedStatus)
            ? parsedStatus
            : GeneratedLanguage.Status.Constructed;

        var dto = new GeneratedLanguage.LanguageDto
        {
            Id = document.Id,
            Name = document.Name,
            Family = document.Family,
            ParentLanguageId = document.ParentLanguageId,
            BranchTick = document.BranchTick,
            CultureId = document.CultureId,
            LexemeIds = document.LexemeIds?.ToArray() ?? Array.Empty<string>(),
            ScriptIds = document.ScriptIds?.ToArray() ?? Array.Empty<string>(),
            Status = status,
            Phonemes = new GeneratedLanguage.Phonemes
            {
                Consonants = document.Phonemes.Consonants ?? Array.Empty<string>(),
                Vowels = document.Phonemes.Vowels ?? Array.Empty<string>(),
                Diphthongs = document.Phonemes.Diphthongs ?? Array.Empty<string>()
            },
            SyllableTemplates = document.SyllableTemplates
                .Select(t => new GeneratedLanguage.Something
                {
                    Pattern = t.Pattern,
                    Weight = t.Weight
                })
                .ToArray()
        };

        return mapper.ToDomain(dto);
    }

    /// <inheritdoc />
    public Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoLanguageDocument>()
                .FirstOrDefault(l => l.Id == id);

            return document is null ? null : ToDomain(document, _mapper);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<LanguageModel>> GetByFamilyAsync(string family, CancellationToken cancellationToken = default)
    {
        if (family is null) throw new ArgumentNullException(nameof(family));

        return Task.Run<IReadOnlyList<LanguageModel>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoLanguageDocument>()
                .Where(l => l.Family == family)
                .ToList();

            return documents
                .Select(d => ToDomain(d, _mapper))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<LanguageModel> CreateAsync(LanguageModel language, CancellationToken cancellationToken = default)
    {
        if (language is null) throw new ArgumentNullException(nameof(language));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(language, _mapper);
            db.Insert<ArangoLanguageDocument>(document);
            return language;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateAsync(LanguageModel language, CancellationToken cancellationToken = default)
    {
        if (language is null) throw new ArgumentNullException(nameof(language));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(language, _mapper);
            db.UpdateById<ArangoLanguageDocument>(document.Key, document);
        }, cancellationToken);
    }
}
