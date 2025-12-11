using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Language.Abstractions;

/// <summary>
/// Repository contract for glyph aggregates.
/// </summary>
public interface IGlyphRepository
{
    Task<Glyph?> GetAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Glyph>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Glyph>> GetByScriptAsync(string scriptId, CancellationToken cancellationToken = default);

    Task<Glyph> CreateAsync(Glyph glyph, CancellationToken cancellationToken = default);
}
