using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;
using SimWorld.Text;

namespace SimWorld.Core.Services;

public sealed class PrimordialNamingService : IPrimordialFieldNamingService
{
    private readonly IPrimordialTrueNameService _trueNameService;
    private readonly INameComposer _nameComposer;

    public PrimordialNamingService(
        IPrimordialTrueNameService trueNameService,
        INameComposer nameComposer)
    {
        _trueNameService = trueNameService ?? throw new ArgumentNullException(nameof(trueNameService));
        _nameComposer = nameComposer ?? throw new ArgumentNullException(nameof(nameComposer));
    }

    public async Task<PrimordialNameResult> ComposeCanonicalPrimordialNameAsync(
        string worldId,
        SemanticField field,
        IReadOnlyList<string> modifiers,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new ArgumentException("World ID cannot be null or whitespace.", nameof(worldId));
        }

        if (modifiers is null)
        {
            throw new ArgumentNullException(nameof(modifiers));
        }

        var canonicalRoot = await _trueNameService
            .GetCanonicalRootAsync(field, cancellationToken)
            .ConfigureAwait(false);

        var entityId = canonicalRoot?.Id ?? $"primordial:{field}";

        var seed = TracerySeedFactory.ForPrimordialName(worldId, entityId);

        var result = _nameComposer.ComposePrimordialName(field, modifiers, seed);

        if (canonicalRoot is null)
        {
            return result;
        }

        // Prefer stored semantic meaning from canonical root while keeping
        // the Tracery-generated surface form and metadata.
        return result with { Meaning = canonicalRoot.Meaning };
    }
}
