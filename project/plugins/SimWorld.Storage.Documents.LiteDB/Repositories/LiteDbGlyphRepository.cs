using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

public sealed class LiteDbGlyphRepository : IGlyphRepository
{
    private readonly GlyphDocumentRepositoryLiteDb _repository;

    public LiteDbGlyphRepository(GlyphDocumentRepositoryLiteDb repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Task<Glyph?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<Glyph>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
    {
        if (lexemeId is null) throw new ArgumentNullException(nameof(lexemeId));

        var list = new List<Glyph>();
        await foreach (var item in _repository.ListByLexemeIdAsync(lexemeId, cancellationToken))
        {
            list.Add(item);
        }

        return list;
    }

    public async Task<IReadOnlyList<Glyph>> GetByScriptAsync(string scriptId, CancellationToken cancellationToken = default)
    {
        if (scriptId is null) throw new ArgumentNullException(nameof(scriptId));

        var list = new List<Glyph>();
        await foreach (var item in _repository.ListByScriptIdAsync(scriptId, cancellationToken))
        {
            list.Add(item);
        }

        return list;
    }

    public async Task<Glyph> CreateAsync(Glyph glyph, CancellationToken cancellationToken = default)
    {
        if (glyph is null) throw new ArgumentNullException(nameof(glyph));

        await _repository.UpsertAsync(glyph.Id, glyph, cancellationToken).ConfigureAwait(false);
        return glyph;
    }
}
