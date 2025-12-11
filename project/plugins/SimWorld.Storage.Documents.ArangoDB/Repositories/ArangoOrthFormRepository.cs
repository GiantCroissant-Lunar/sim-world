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
internal sealed class ArangoOrthFormDocument
{
    public const string CollectionName = "orth_forms";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string LexemeId { get; set; } = string.Empty;

    public string ScriptId { get; set; } = string.Empty;

    public string Surface { get; set; } = string.Empty;

    public List<string> DerivationChain { get; set; } = new();

    public long CreatedTick { get; set; }

    public string? Ipa { get; set; }
}

[CollectionProperty(CollectionName = CollectionName)]
internal sealed class ArangoOrthFormOfEdgeDocument
{
    public const string CollectionName = "orthform_of";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
    public string From { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
    public string To { get; set; } = string.Empty;
}

/// <summary>
/// ArangoDB implementation of <see cref="IOrthFormRepository"/>.
/// </summary>
public sealed class ArangoOrthFormRepository : IOrthFormRepository
{
    private readonly ArangoDbContext _context;
    private readonly ILanguageModelMapper _mapper;

    private const string CollectionName = ArangoOrthFormDocument.CollectionName;

    public ArangoOrthFormRepository(ArangoDbContext context, ILanguageModelMapper mapper)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    private static ArangoOrthFormDocument ToDocument(OrthForm orthForm, ILanguageModelMapper mapper)
    {
        if (orthForm is null) throw new ArgumentNullException(nameof(orthForm));

        var dto = mapper.ToDto(orthForm);

        return new ArangoOrthFormDocument
        {
            Key = dto.Id,
            Id = dto.Id,
            LexemeId = dto.LexemeId,
            ScriptId = dto.ScriptId,
            Surface = dto.Surface,
            DerivationChain = (dto.DerivationChain ?? Array.Empty<string>()).ToList(),
            CreatedTick = dto.CreatedTick,
            Ipa = dto.Ipa
        };
    }

    private static OrthForm ToDomain(ArangoOrthFormDocument document, ILanguageModelMapper mapper)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var dto = new GeneratedLanguage.OrthFormDto
        {
            Id = document.Id,
            LexemeId = document.LexemeId,
            ScriptId = document.ScriptId,
            Surface = document.Surface,
            DerivationChain = document.DerivationChain?.ToArray() ?? Array.Empty<string>(),
            CreatedTick = document.CreatedTick,
            Ipa = document.Ipa
        };

        return mapper.ToDomain(dto);
    }

    /// <inheritdoc />
    public Task<OrthForm?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoOrthFormDocument>()
                .FirstOrDefault(o => o.Id == id);

            return document is null ? null : ToDomain(document, _mapper);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<OrthForm>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
    {
        if (lexemeId is null) throw new ArgumentNullException(nameof(lexemeId));

        return Task.Run<IReadOnlyList<OrthForm>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoOrthFormDocument>()
                .Where(o => o.LexemeId == lexemeId)
                .ToList();

            return documents
                .Select(d => ToDomain(d, _mapper))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<OrthForm> CreateAsync(OrthForm orthForm, CancellationToken cancellationToken = default)
    {
        if (orthForm is null) throw new ArgumentNullException(nameof(orthForm));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(orthForm, _mapper);
            db.Insert<ArangoOrthFormDocument>(document);

            var edge = new ArangoOrthFormOfEdgeDocument
            {
                Key = Guid.NewGuid().ToString("N"),
                From = $"{ArangoOrthFormDocument.CollectionName}/{document.Id}",
                To = $"{ArangoLexemeDocument.CollectionName}/{document.LexemeId}"
            };

            db.Insert<ArangoOrthFormOfEdgeDocument>(edge);
            return orthForm;
        }, cancellationToken);
    }
}
