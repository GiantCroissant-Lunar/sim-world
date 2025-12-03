using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Language.Models;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Repository contract for orthographic forms.
/// </summary>
public interface IOrthFormRepository
{
    Task<OrthForm?> GetAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrthForm>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default);

    Task<OrthForm> CreateAsync(OrthForm orthForm, CancellationToken cancellationToken = default);
}
