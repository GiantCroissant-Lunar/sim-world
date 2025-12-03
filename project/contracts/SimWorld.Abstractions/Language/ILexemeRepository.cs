using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Language.Models;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Repository contract for lexeme aggregates.
/// </summary>
public interface ILexemeRepository
{
    Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default);

    Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken cancellationToken = default);

    Task UpdateAsync(Lexeme lexeme, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies a batch of sound change updates to a set of lexemes.
    /// </summary>
    Task UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes, CancellationToken cancellationToken = default);
}
