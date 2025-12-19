using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Time;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Ecs;

public sealed class OrthographySystem : BaseSystem
{
    private readonly ILexemeRepository _lexemeRepository;
    private readonly IOrthFormRepository _orthFormRepository;
    private readonly IGlyphRepository _glyphRepository;
    private readonly ICjkScriptGenerator _scriptGenerator;

    public OrthographySystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ILexemeRepository lexemeRepository,
        IOrthFormRepository orthFormRepository,
        IGlyphRepository glyphRepository,
        ICjkScriptGenerator scriptGenerator)
        : base(world, eventStore, clock)
    {
        _lexemeRepository = lexemeRepository ?? throw new ArgumentNullException(nameof(lexemeRepository));
        _orthFormRepository = orthFormRepository ?? throw new ArgumentNullException(nameof(orthFormRepository));
        _glyphRepository = glyphRepository ?? throw new ArgumentNullException(nameof(glyphRepository));
        _scriptGenerator = scriptGenerator ?? throw new ArgumentNullException(nameof(scriptGenerator));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public async Task<OrthForm> GenerateLatinFormAsync(
        Lexeme lexeme,
        string scriptId,
        long tick,
        CancellationToken cancellationToken = default)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));
        if (string.IsNullOrWhiteSpace(scriptId)) throw new ArgumentException("ScriptId cannot be null or whitespace.", nameof(scriptId));
        if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));

        var createdTick = AbstractionsCanonicalTick.FromLong(tick);
        var normalizedScriptId = scriptId.Trim();
        var id = $"orth_{normalizedScriptId}_{lexeme.Id}".ToLowerInvariant();
        var surface = string.IsNullOrWhiteSpace(lexeme.AbstractPhonology)
            ? lexeme.Gloss
            : lexeme.AbstractPhonology;

        var orth = new OrthForm
        {
            Id = id,
            LexemeId = lexeme.Id,
            ScriptId = normalizedScriptId,
            Surface = surface,
            DerivationChain = Array.Empty<string>(),
            CreatedTick = createdTick,
            Ipa = lexeme.AbstractPhonology
        };

        var created = await _orthFormRepository.CreateAsync(orth, cancellationToken).ConfigureAwait(false);

        var orthFormIds = new List<string>(lexeme.OrthFormIds ?? Array.Empty<string>())
        {
            created.Id
        };

        var updatedLexeme = lexeme with { OrthFormIds = orthFormIds };

        await _lexemeRepository.UpdateAsync(updatedLexeme, cancellationToken).ConfigureAwait(false);

        return created;
    }

    public async Task<Glyph> GenerateCjkFormAsync(
        Lexeme lexeme,
        string scriptId,
        string worldId,
        long tick,
        CancellationToken cancellationToken = default)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));
        if (string.IsNullOrWhiteSpace(scriptId)) throw new ArgumentException("ScriptId cannot be null or whitespace.", nameof(scriptId));
        if (string.IsNullOrWhiteSpace(worldId)) throw new ArgumentException("WorldId cannot be null or whitespace.", nameof(worldId));
        if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));

        var createdTick = AbstractionsCanonicalTick.FromLong(tick);
        var glyph = _scriptGenerator.GenerateGlyph(lexeme, scriptId, worldId, GlyphStyle.Regular, createdTick);
        var created = await _glyphRepository.CreateAsync(glyph, cancellationToken).ConfigureAwait(false);

        var glyphIds = new List<string>(lexeme.GlyphIds ?? Array.Empty<string>())
        {
            created.Id
        };

        var updatedLexeme = lexeme with { GlyphIds = glyphIds };

        await _lexemeRepository.UpdateAsync(updatedLexeme, cancellationToken).ConfigureAwait(false);

        return created;
    }
}
