using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

public sealed class LiteDbOrthFormRepository : IOrthFormRepository
{
    private readonly OrthFormDocumentRepositoryLiteDb _repository;

    public LiteDbOrthFormRepository(OrthFormDocumentRepositoryLiteDb repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Task<OrthForm?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<OrthForm>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
    {
        if (lexemeId is null) throw new ArgumentNullException(nameof(lexemeId));

        var list = new List<OrthForm>();
        await foreach (var item in _repository.ListByLexemeIdAsync(lexemeId, cancellationToken))
        {
            list.Add(item);
        }

        return list;
    }

    public async Task<OrthForm> CreateAsync(OrthForm orthForm, CancellationToken cancellationToken = default)
    {
        if (orthForm is null) throw new ArgumentNullException(nameof(orthForm));

        await _repository.UpsertAsync(orthForm.Id, orthForm, cancellationToken).ConfigureAwait(false);
        return orthForm;
    }
}
