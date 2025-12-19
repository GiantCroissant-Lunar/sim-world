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
using SimWorld.Core.Services;
using Xunit;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class GlyphGenerationSystemTests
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

    private sealed class InMemoryLexemeRepository : ILexemeRepository
    {
        private readonly List<Lexeme> _lexemes;

        public InMemoryLexemeRepository(IEnumerable<Lexeme> lexemes)
        {
            _lexemes = new List<Lexeme>(lexemes);
        }

        public Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult<Lexeme?>(_lexemes.FirstOrDefault(l => l.Id == id));

        public Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Lexeme> result = _lexemes.Where(l => l.LanguageId == languageId).ToList().AsReadOnly();
            return Task.FromResult(result);
        }

        public Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            _lexemes.Add(lexeme);
            return Task.FromResult(lexeme);
        }

        public Task UpdateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            var index = _lexemes.FindIndex(l => l.Id == lexeme.Id);
            if (index >= 0)
            {
                _lexemes[index] = lexeme;
            }
            return Task.CompletedTask;
        }

        public Task UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes, CancellationToken cancellationToken = default)
        {
            foreach (var lexeme in lexemes)
            {
                var index = _lexemes.FindIndex(l => l.Id == lexeme.Id);
                if (index >= 0)
                {
                    _lexemes[index] = lexeme;
                }
            }

            return Task.CompletedTask;
        }

        public IReadOnlyList<Lexeme> Snapshot() => _lexemes.AsReadOnly();
    }

    private sealed class InMemoryGlyphRepository : IGlyphRepository
    {
        private readonly List<Glyph> _glyphs = new();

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

    private static Lexeme CreateLexeme(string id)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = "lang_cjk",
            Gloss = "test",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "lin",
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Fact]
    public async Task UpdateAsync_creates_glyphs_and_updates_lexeme_ids_when_missing()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();

        var lexeme = CreateLexeme("lex1");
        var lexRepo = new InMemoryLexemeRepository(new[] { lexeme });
        var glyphRepo = new InMemoryGlyphRepository();
        var generator = new CjkScriptGenerator();

        var system = new GlyphGenerationSystem(
            world,
            store,
            clock,
            lexRepo,
            glyphRepo,
            generator,
            worldId: "world_cjk",
            languageId: "lang_cjk",
            scriptId: "cjk_test",
            style: GlyphStyle.Regular);

        await system.UpdateAsync();

        var glyphs = glyphRepo.Snapshot();
        var updatedLexemes = lexRepo.Snapshot();

        Assert.Single(glyphs);
        var glyph = glyphs[0];
        Assert.Equal("lex1", glyph.LexemeId);
        Assert.Equal("cjk_test", glyph.ScriptId);

        Assert.Single(updatedLexemes);
        var updatedLexeme = updatedLexemes[0];
        Assert.Contains(glyph.Id, updatedLexeme.GlyphIds);

        // Verify GlyphGenerated event payload
        Assert.Single(store.AppendedEvents);
        var evt = store.AppendedEvents[0];
        Assert.Equal("GlyphGenerated", evt.EventType);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Script", evt.EntityType);
        Assert.Equal("cjk_test", evt.EntityId);

        var root = evt.Payload.RootElement;
        Assert.Equal("lang_cjk", root.GetProperty("languageId").GetString());
        Assert.Equal("cjk_test", root.GetProperty("scriptId").GetString());

        var payloadGlyphIds = root.GetProperty("glyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        var payloadLexemeIds = root.GetProperty("lexemeIds").EnumerateArray().Select(e => e.GetString()).ToArray();

        Assert.Contains(glyph.Id, payloadGlyphIds);
        Assert.Contains("lex1", payloadLexemeIds);

        var examples = root.GetProperty("examples").EnumerateArray().ToArray();
        Assert.Equal(root.GetProperty("exampleCount").GetInt32(), examples.Length);

        var example = Assert.Single(examples);
        Assert.Equal(glyph.Id, example.GetProperty("glyphId").GetString());
        Assert.Equal("lex1", example.GetProperty("lexemeId").GetString());
        Assert.Equal(glyph.GlyphCode, example.GetProperty("code").GetString());
        Assert.Equal(glyph.Style.ToString(), example.GetProperty("style").GetString());
        Assert.Equal(glyph.StrokeCount, example.GetProperty("strokes").GetInt32());
    }

    [Fact]
    public async Task UpdateAsync_does_not_duplicate_glyphs_when_already_present()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();

        var lexeme = CreateLexeme("lex_existing");
        var lexRepo = new InMemoryLexemeRepository(new[] { lexeme });
        var glyphRepo = new InMemoryGlyphRepository();
        var generator = new CjkScriptGenerator();

        // First run: create glyph
        var system = new GlyphGenerationSystem(
            world,
            store,
            clock,
            lexRepo,
            glyphRepo,
            generator,
            worldId: "world_cjk",
            languageId: "lang_cjk",
            scriptId: "cjk_test",
            style: GlyphStyle.Regular);

        await system.UpdateAsync();

        var glyphsAfterFirst = glyphRepo.Snapshot();
        Assert.Single(glyphsAfterFirst);

        // Second run: should not create a duplicate glyph
        await system.UpdateAsync();

        var glyphsAfterSecond = glyphRepo.Snapshot();
        Assert.Single(glyphsAfterSecond);
    }
}
