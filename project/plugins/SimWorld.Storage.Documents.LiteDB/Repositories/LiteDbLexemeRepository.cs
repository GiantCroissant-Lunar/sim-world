using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

public sealed class LiteDbLexemeRepository : ILexemeRepository
{
    private readonly LexemeDocumentRepositoryLiteDb _repository;

    public LiteDbLexemeRepository(LexemeDocumentRepositoryLiteDb repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
    {
        if (languageId is null) throw new ArgumentNullException(nameof(languageId));

        var list = new List<Lexeme>();
        await foreach (var item in _repository.ListByLanguageIdAsync(languageId, cancellationToken))
        {
            list.Add(item);
        }

        return list;
    }

    public async Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));

        await _repository.UpsertAsync(lexeme.Id, lexeme, cancellationToken).ConfigureAwait(false);
        return lexeme;
    }

    public Task UpdateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));

        return _repository.UpsertAsync(lexeme.Id, lexeme, cancellationToken);
    }

    public async Task UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes, CancellationToken cancellationToken = default)
    {
        if (lexemes is null) throw new ArgumentNullException(nameof(lexemes));

        foreach (var lexeme in lexemes)
        {
            await _repository.UpsertAsync(lexeme.Id, lexeme, cancellationToken).ConfigureAwait(false);
        }
    }
}
