using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Language.Models;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Provides etymology queries over the language graph, including chains and cognates.
/// </summary>
public interface IEtymologyService
{
    /// <summary>
    /// Gets the full etymology chain for a lexeme, walking back through all known
    /// ancestor lexemes (including across languages) until a root or primordial form
    /// is reached.
    /// </summary>
    /// <param name="lexemeId">Identifier of the lexeme whose etymology to retrieve.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// A task that resolves to an ordered list of lexemes representing the etymology
    /// chain, starting from the specified lexeme and walking back in time.
    /// </returns>
    Task<IReadOnlyList<Lexeme>> GetEtymologyChainAsync(
        string lexemeId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds cognates (lexemes sharing a common ancestor) for a given proto-lexeme
    /// or etymological root.
    /// </summary>
    /// <param name="protoLexemeId">Identifier of the proto-lexeme or etymological root.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// A task that resolves to a collection of lexemes that are cognate with the
    /// specified proto-lexeme.
    /// </returns>
    Task<IReadOnlyList<Lexeme>> FindCognatesAsync(
        string protoLexemeId,
        CancellationToken cancellationToken = default);
}
