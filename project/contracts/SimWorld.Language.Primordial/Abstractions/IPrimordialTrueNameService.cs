using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Language.Primordial;

public interface IPrimordialTrueNameService
{
    Task<PrimordialLexeme?> GetCanonicalRootAsync(
        SemanticField field,
        CancellationToken cancellationToken = default);
}
