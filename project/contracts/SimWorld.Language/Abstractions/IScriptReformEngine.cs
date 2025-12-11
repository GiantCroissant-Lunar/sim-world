using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Language.Abstractions;

/// <summary>
/// Defines operations for generating and applying script reforms, such as glyph simplification.
/// </summary>
public interface IScriptReformEngine
{
    /// <summary>
    /// Generates a set of candidate simplified glyphs for a script without mutating storage.
    /// This can be used to preview the effects of a script reform.
    /// </summary>
    /// <param name="scriptId">Identifier of the script being reformed.</param>
    /// <param name="existingGlyphs">Existing glyphs in the script.</param>
    /// <param name="targetMaxStrokeCount">Desired upper bound on stroke counts after reform.</param>
    /// <returns>A read-only list of simplified glyphs corresponding to <paramref name="existingGlyphs"/>.</returns>
    IReadOnlyList<Glyph> GenerateSimplificationReform(
        string scriptId,
        IReadOnlyList<Glyph> existingGlyphs,
        int targetMaxStrokeCount);

    /// <summary>
    /// Applies a script reform to the specified script, returning the simplified glyphs
    /// that were created or updated as part of the reform.
    /// </summary>
    /// <param name="scriptId">Identifier of the script being reformed.</param>
    /// <param name="existingGlyphs">Existing glyphs to consider for reform.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that resolves to the collection of simplified glyphs.</returns>
    Task<IReadOnlyList<Glyph>> ApplyReformAsync(
        string scriptId,
        IReadOnlyList<Glyph> existingGlyphs,
        CancellationToken cancellationToken = default);
}
