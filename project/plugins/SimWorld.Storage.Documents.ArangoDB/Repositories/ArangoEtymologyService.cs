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

/// <summary>
/// ArangoDB-backed implementation of <see cref="IEtymologyService"/> that
/// uses the <c>lexemes</c> collection and the <see cref="Lexeme.EtymologyId"/>
/// parent pointer to answer etymology queries.
/// </summary>
public sealed class ArangoEtymologyService : IEtymologyService
{
    private readonly ArangoDbContext _context;
    private readonly ILanguageModelMapper _mapper;

    public ArangoEtymologyService(ArangoDbContext context, ILanguageModelMapper mapper)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Lexeme>> GetEtymologyChainAsync(
        string lexemeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(lexemeId))
        {
            throw new ArgumentException("Lexeme ID cannot be null or whitespace.", nameof(lexemeId));
        }

        return Task.Run<IReadOnlyList<Lexeme>>(() =>
        {
            using var db = _context.CreateDatabase();

            var result = new List<Lexeme>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var currentId = lexemeId;

            while (!string.IsNullOrWhiteSpace(currentId))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!visited.Add(currentId))
                {
                    // Detected a cycle; stop walking further to avoid infinite loops.
                    break;
                }

                var document = db.Query<ArangoLexemeDocument>()
                    .FirstOrDefault(l => l.Id == currentId);

                if (document is null)
                {
                    break;
                }

                var lexeme = ToDomain(document, _mapper);
                result.Add(lexeme);

                currentId = document.EtymologyId;
            }

            return (IReadOnlyList<Lexeme>)result.AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Lexeme>> FindCognatesAsync(
        string protoLexemeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(protoLexemeId))
        {
            throw new ArgumentException("Proto lexeme ID cannot be null or whitespace.", nameof(protoLexemeId));
        }

        return Task.Run<IReadOnlyList<Lexeme>>(() =>
        {
            using var db = _context.CreateDatabase();

            var result = new List<Lexeme>();
            var visited = new HashSet<string>(StringComparer.Ordinal)
            {
                protoLexemeId
            };

            var queue = new Queue<string>();
            queue.Enqueue(protoLexemeId);

            while (queue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var currentRoot = queue.Dequeue();

                var children = db.Query<ArangoLexemeDocument>()
                    .Where(l => l.EtymologyId == currentRoot)
                    .ToList();

                foreach (var child in children)
                {
                    if (!visited.Add(child.Id))
                    {
                        continue;
                    }

                    var lexeme = ToDomain(child, _mapper);
                    result.Add(lexeme);

                    if (!string.IsNullOrWhiteSpace(child.Id))
                    {
                        queue.Enqueue(child.Id);
                    }
                }
            }

            return (IReadOnlyList<Lexeme>)result.AsReadOnly();
        }, cancellationToken);
    }

    private static Lexeme ToDomain(ArangoLexemeDocument document, ILanguageModelMapper mapper)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));
        if (mapper is null) throw new ArgumentNullException(nameof(mapper));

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
}
