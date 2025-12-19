using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Ecs;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class ScriptReformSystemTests
{
    private sealed class RecordingEventStore : IEventStore
    {
        public List<WorldEvent> AppendedEvents { get; } = new();

        public Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
        {
            AppendedEvents.Add(@event);
            return Task.FromResult(@event);
        }

        public Task<WorldEvent?> GetLastEvent(string worldId, CancellationToken cancellationToken = default)
            => Task.FromResult<WorldEvent?>(null);

        public Task<IReadOnlyList<WorldEvent>> QueryEvents(EventQuery query, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<WorldEvent>>(Array.Empty<WorldEvent>());

        public Task<HashChainVerificationResult> VerifyIntegrity(string worldId, CancellationToken cancellationToken = default)
            => Task.FromResult(new HashChainVerificationResult { WorldId = worldId, IsValid = true, EventsChecked = 0 });
    }

    private sealed class NoOpClock : ICanonicalClock
    {
        public CanonicalTick CurrentTick { get; private set; } = new(0);

        public EpochMarker CurrentEpoch { get; private set; } = new()
        {
            Name = "Test",
            StartTick = new CanonicalTick(0),
            EndTickExclusive = null
        };

        public void Advance(long ticks = 1) => CurrentTick = CurrentTick + ticks;
    }

    private sealed class InMemoryGlyphRepository : IGlyphRepository
    {
        private readonly List<Glyph> _glyphs;

        public InMemoryGlyphRepository(IEnumerable<Glyph> glyphs)
        {
            _glyphs = new List<Glyph>(glyphs);
        }

        public Task<Glyph?> GetAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult<Glyph?>(_glyphs.FirstOrDefault(g => g.Id == id));

        public Task<IReadOnlyList<Glyph>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Glyph> result = _glyphs.Where(g => g.LexemeId == lexemeId).ToList().AsReadOnly();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<Glyph>> GetByScriptAsync(string scriptId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Glyph> result = _glyphs.Where(g => g.ScriptId == scriptId).ToList().AsReadOnly();
            return Task.FromResult(result);
        }

        public Task<Glyph> CreateAsync(Glyph glyph, CancellationToken cancellationToken = default)
        {
            _glyphs.Add(glyph);
            return Task.FromResult(glyph);
        }

        public IReadOnlyList<Glyph> Snapshot() => _glyphs.AsReadOnly();
    }

    private sealed class FakeScriptReformEngine : IScriptReformEngine
    {
        private readonly IReadOnlyList<Glyph> _result;

        public FakeScriptReformEngine(IReadOnlyList<Glyph> result)
        {
            _result = result;
        }

        public IReadOnlyList<Glyph> GenerateSimplificationReform(string scriptId, IReadOnlyList<Glyph> existingGlyphs, int targetMaxStrokeCount)
        {
            return _result;
        }

        public Task<IReadOnlyList<Glyph>> ApplyReformAsync(string scriptId, IReadOnlyList<Glyph> existingGlyphs, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_result);
        }
    }

    private static Glyph CreateGlyph(string id, string lexemeId, string scriptId, int strokes)
    {
        return new Glyph
        {
            Id = id,
            LexemeId = lexemeId,
            ScriptId = scriptId,
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = Array.Empty<string>(),
            GlyphCode = "U+E001",
            StrokeCount = strokes,
            Style = GlyphStyle.Regular,
            SimplifiedFrom = null,
            CreatedTick = Plate.TimeDete.Time.Primitives.CanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };
    }

    [Fact]
    public async Task UpdateAsync_creates_simplified_glyphs_and_emits_ScriptReform_event()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();

        var original1 = CreateGlyph("g1", "lex1", "cjk_reform", 20);
        var original2 = CreateGlyph("g2", "lex2", "cjk_reform", 18);

        var repo = new InMemoryGlyphRepository(new[] { original1, original2 });

        var simplified1 = original1 with
        {
            Id = "g1_simpl",
            StrokeCount = 10,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = original1.Id
        };

        var simplified2 = original2 with
        {
            Id = "g2_simpl",
            StrokeCount = 9,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = original2.Id
        };

        var engine = new FakeScriptReformEngine(new[] { simplified1, simplified2 });

        var system = new ScriptReformSystem(
            world,
            store,
            clock,
            repo,
            engine,
            worldId: "world_reform",
            languageId: "lang_cjk",
            scriptId: "cjk_reform");

        await system.UpdateAsync();

        var glyphs = repo.Snapshot();
        Assert.Equal(4, glyphs.Count); // two originals + two simplified

        Assert.Single(store.AppendedEvents);
        var evt = store.AppendedEvents[0];
        Assert.Equal("ScriptReform", evt.EventType);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Script", evt.EntityType);
        Assert.Equal("cjk_reform", evt.EntityId);

        // Verify payload structure
        var root = evt.Payload.RootElement;
        Assert.Equal("lang_cjk", root.GetProperty("languageId").GetString());
        Assert.Equal("cjk_reform", root.GetProperty("scriptId").GetString());

        var simplifiedIds = root.GetProperty("simplifiedGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        var ancestorIds = root.GetProperty("ancestorGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();

        Assert.Contains("g1_simpl", simplifiedIds);
        Assert.Contains("g2_simpl", simplifiedIds);
        Assert.Contains("g1", ancestorIds);
        Assert.Contains("g2", ancestorIds);

        var examples = root.GetProperty("examples").EnumerateArray().ToArray();
        Assert.Equal(root.GetProperty("exampleCount").GetInt32(), examples.Length);

        // Check that examples contain before/after stroke counts consistent with our setup.
        var example1 = examples.Single(e => e.GetProperty("glyphId").GetString() == "g1_simpl");
        Assert.Equal(20, example1.GetProperty("beforeStrokes").GetInt32());
        Assert.Equal(10, example1.GetProperty("afterStrokes").GetInt32());

        var example2 = examples.Single(e => e.GetProperty("glyphId").GetString() == "g2_simpl");
        Assert.Equal(18, example2.GetProperty("beforeStrokes").GetInt32());
        Assert.Equal(9, example2.GetProperty("afterStrokes").GetInt32());
    }
}
