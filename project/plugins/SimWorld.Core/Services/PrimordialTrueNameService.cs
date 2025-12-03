using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;

namespace SimWorld.Core.Services;

public sealed class PrimordialTrueNameService : IPrimordialTrueNameService
{
    private readonly IPrimordialLexemeRepository _repository;

    public PrimordialTrueNameService(IPrimordialLexemeRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<PrimordialLexeme?> GetCanonicalRootAsync(
        SemanticField field,
        CancellationToken cancellationToken = default)
    {
        var lexemes = await _repository.GetBySemanticFieldAsync(field).ConfigureAwait(false);

        if (lexemes == null || lexemes.Count == 0)
        {
            return null;
        }

        // Deterministic selection: pick the lexeme with the smallest Id
        return lexemes
            .OrderBy(l => l.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
