using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Time;

namespace SimWorld.Ecs;

/// <summary>
/// ECS system that applies script simplification reforms to existing glyphs
/// for a given script, using <see cref="IScriptReformEngine"/> and
/// <see cref="IGlyphRepository"/>, and emits a ScriptReform world event.
/// </summary>
public sealed class ScriptReformSystem : BaseSystem
{
    private readonly IGlyphRepository _glyphRepository;
    private readonly IScriptReformEngine _reformEngine;
    private readonly string _worldId;
    private readonly string _languageId;
    private readonly string _scriptId;

    public ScriptReformSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        IGlyphRepository glyphRepository,
        IScriptReformEngine reformEngine,
        string worldId,
        string languageId,
        string scriptId)
        : base(world, eventStore, clock)
    {
        _glyphRepository = glyphRepository ?? throw new ArgumentNullException(nameof(glyphRepository));
        _reformEngine = reformEngine ?? throw new ArgumentNullException(nameof(reformEngine));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _languageId = languageId ?? throw new ArgumentNullException(nameof(languageId));
        _scriptId = scriptId ?? throw new ArgumentNullException(nameof(scriptId));
    }

    /// <inheritdoc />
    public override async Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        var existingGlyphs = await _glyphRepository.GetByScriptAsync(_scriptId, cancellationToken)
            .ConfigureAwait(false);

        if (existingGlyphs is null || existingGlyphs.Count == 0)
        {
            return;
        }

        var simplifiedGlyphs = await _reformEngine.ApplyReformAsync(_scriptId, existingGlyphs, cancellationToken)
            .ConfigureAwait(false);

        if (simplifiedGlyphs is null || simplifiedGlyphs.Count == 0)
        {
            return;
        }

        var createdGlyphs = new List<Glyph>();
        foreach (var glyph in simplifiedGlyphs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var created = await _glyphRepository.CreateAsync(glyph, cancellationToken)
                .ConfigureAwait(false);
            createdGlyphs.Add(created);
        }

        if (createdGlyphs.Count == 0)
        {
            return;
        }

        // Build ScriptReform payload.
        var now = DateTimeOffset.UtcNow;
        var simplifiedIds = createdGlyphs.Select(g => g.Id).ToArray();
        var ancestorIds = createdGlyphs
            .Select(g => g.SimplifiedFrom)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToArray();

        var originalsById = existingGlyphs.ToDictionary(g => g.Id);
        var examples = createdGlyphs
            .Take(10)
            .Select(g =>
            {
                originalsById.TryGetValue(g.SimplifiedFrom ?? string.Empty, out var orig);
                return new
                {
                    glyphId = g.Id,
                    simplifiedFrom = g.SimplifiedFrom,
                    beforeStrokes = orig?.StrokeCount,
                    afterStrokes = g.StrokeCount
                };
            })
            .ToArray();

        var payload = new
        {
            languageId = _languageId,
            scriptId = _scriptId,
            simplifiedGlyphIds = simplifiedIds,
            ancestorGlyphIds = ancestorIds,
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
            EventType = "ScriptReform",
            DomainLayer = "Language",
            EntityType = "Script",
            EntityId = _scriptId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Applied script reform to script '{_scriptId}' for language '{_languageId}'.",
            SignificanceScore = null
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }
}
