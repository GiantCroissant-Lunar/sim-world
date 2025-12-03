using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;
using SimWorld.Text;

namespace SimWorld.Core.Services;

public interface IPrimordialFieldNamingService
{
    Task<PrimordialNameResult> ComposeCanonicalPrimordialNameAsync(
        string worldId,
        SemanticField field,
        IReadOnlyList<string> modifiers,
        CancellationToken cancellationToken = default);
}
