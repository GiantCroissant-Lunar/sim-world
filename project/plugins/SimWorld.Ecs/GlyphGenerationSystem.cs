using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Time;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Ecs;

/// <summary>
/// ECS system that ensures lexemes for a given language and script have
/// corresponding CJK-style glyphs, using <see cref="ICjkScriptGenerator"/>
/// and <see cref="IGlyphRepository"/>.
/// </summary>
public sealed class GlyphGenerationSystem : BaseSystem
{
    private readonly ILexemeRepository _lexemeRepository;
    private readonly IGlyphRepository _glyphRepository;
    private readonly ICjkScriptGenerator _scriptGenerator;
    private readonly string _worldId;
    private readonly string _languageId;
    private readonly string _scriptId;
    private readonly GlyphStyle _style;

    /// <summary>
    /// Initializes a new instance of the <see cref="GlyphGenerationSystem"/> class.
    /// </summary>
    /// <param name="world">Simulation world this system operates on.</param>
    /// <param name="eventStore">Event store for emitting glyph-related events (reserved for future use).</param>
    /// <param name="clock">Canonical clock used for simulation time.</param>
    /// <param name="lexemeRepository">Repository for lexemes.</param>
    /// <param name="glyphRepository">Repository for glyphs.</param>
    /// <param name="scriptGenerator">CJK script generator used to create glyphs.</param>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="languageId">Identifier of the language whose lexemes are targeted.</param>
    /// <param name="scriptId">Identifier of the CJK script (e.g., "cjk_elvish").</param>
    /// <param name="style">Glyph style to generate (e.g., Regular, Oracle).</param>
    public GlyphGenerationSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ILexemeRepository lexemeRepository,
        IGlyphRepository glyphRepository,
        ICjkScriptGenerator scriptGenerator,
        string worldId,
        string languageId,
        string scriptId,
        GlyphStyle style)
        : base(world, eventStore, clock)
    {
        _lexemeRepository = lexemeRepository ?? throw new ArgumentNullException(nameof(lexemeRepository));
        _glyphRepository = glyphRepository ?? throw new ArgumentNullException(nameof(glyphRepository));
        _scriptGenerator = scriptGenerator ?? throw new ArgumentNullException(nameof(scriptGenerator));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _languageId = languageId ?? throw new ArgumentNullException(nameof(languageId));
        _scriptId = scriptId ?? throw new ArgumentNullException(nameof(scriptId));
        _style = style;
    }

    /// <inheritdoc />
    public override async Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        // Load all lexemes for the language.
        var lexemes = await _lexemeRepository.GetByLanguageAsync(_languageId, cancellationToken)
            .ConfigureAwait(false);

        if (lexemes is null || lexemes.Count == 0)
        {
            return;
        }

        var updatedLexemes = new List<Lexeme>();
        var createdGlyphs = new List<Glyph>();

        foreach (var lexeme in lexemes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Skip lexemes that already have at least one glyph for this script.
            var existingGlyphs = await _glyphRepository.GetByLexemeAsync(lexeme.Id, cancellationToken)
                .ConfigureAwait(false);

            if (existingGlyphs.Any(g => string.Equals(g.ScriptId, _scriptId, StringComparison.Ordinal)))
            {
                continue;
            }

            var canonicalTick = AbstractionsCanonicalTick.FromLong(Clock.CurrentTick.Value);
            var glyph = _scriptGenerator.GenerateGlyph(lexeme, _scriptId, _worldId, _style, canonicalTick);
            var created = await _glyphRepository.CreateAsync(glyph, cancellationToken).ConfigureAwait(false);
            createdGlyphs.Add(created);

            // Append glyph id to lexeme's GlyphIds list.
            var glyphIds = new List<string>(lexeme.GlyphIds ?? Array.Empty<string>())
            {
                created.Id
            };

            var updatedLexeme = lexeme with { GlyphIds = glyphIds };
            updatedLexemes.Add(updatedLexeme);
        }

        if (updatedLexemes.Count == 0)
        {
            return;
        }

        await _lexemeRepository.UpdateBatchAsync(updatedLexemes, cancellationToken)
            .ConfigureAwait(false);

        // Emit a single glyph-generation world event summarising created glyphs.
        if (createdGlyphs.Count == 0)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var generatedGlyphIds = createdGlyphs.Select(g => g.Id).ToArray();
        var lexemeIds = createdGlyphs.Select(g => g.LexemeId).Distinct().ToArray();

        var examples = createdGlyphs
            .Take(10)
            .Select(g => new
            {
                glyphId = g.Id,
                lexemeId = g.LexemeId,
                code = g.GlyphCode,
                style = g.Style.ToString(),
                strokes = g.StrokeCount
            })
            .ToArray();

        var payload = new
        {
            languageId = _languageId,
            scriptId = _scriptId,
            glyphIds = generatedGlyphIds,
            lexemeIds,
            exampleCount = examples.Length,
            examples
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "GlyphGenerated",
            DomainLayer = "Language",
            EntityType = "Script",
            EntityId = _scriptId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Generated {createdGlyphs.Count} glyph(s) for language '{_languageId}' script '{_scriptId}'.",
            SignificanceScore = null
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }
}
