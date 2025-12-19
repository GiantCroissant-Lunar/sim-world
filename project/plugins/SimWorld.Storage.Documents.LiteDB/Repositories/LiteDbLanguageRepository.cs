using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

public sealed class LiteDbLanguageRepository : ILanguageRepository
{
    private readonly LanguageDocumentRepositoryLiteDb _repository;

    public LiteDbLanguageRepository(LanguageDocumentRepositoryLiteDb repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<LanguageModel>> GetByFamilyAsync(string family, CancellationToken cancellationToken = default)
    {
        if (family is null) throw new ArgumentNullException(nameof(family));

        var list = new List<LanguageModel>();
        await foreach (var item in _repository.ListByFamilyAsync(family, cancellationToken))
        {
            list.Add(item);
        }

        return list;
    }

    public async Task<LanguageModel> CreateAsync(LanguageModel language, CancellationToken cancellationToken = default)
    {
        if (language is null) throw new ArgumentNullException(nameof(language));

        await _repository.UpsertAsync(language.Id, language, cancellationToken).ConfigureAwait(false);
        return language;
    }

    public Task UpdateAsync(LanguageModel language, CancellationToken cancellationToken = default)
    {
        if (language is null) throw new ArgumentNullException(nameof(language));

        return _repository.UpsertAsync(language.Id, language, cancellationToken);
    }
}
