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
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class OrthographySystemTests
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

        public IReadOnlyList<Lexeme> Lexemes => _lexemes.AsReadOnly();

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
    }

    private sealed class InMemoryOrthFormRepository : IOrthFormRepository
    {
        private readonly List<OrthForm> _forms = new();

        public IReadOnlyList<OrthForm> Forms => _forms.AsReadOnly();

        public Task<OrthForm?> GetAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult<OrthForm?>(_forms.FirstOrDefault(f => f.Id == id));

        public Task<IReadOnlyList<OrthForm>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<OrthForm> result = _forms.Where(f => f.LexemeId == lexemeId).ToList().AsReadOnly();
            return Task.FromResult(result);
        }

        public Task<OrthForm> CreateAsync(OrthForm orthForm, CancellationToken cancellationToken = default)
        {
            _forms.Add(orthForm);
            return Task.FromResult(orthForm);
        }
    }

    private sealed class InMemoryGlyphRepository : IGlyphRepository
    {
        private readonly List<Glyph> _glyphs = new();

        public IReadOnlyList<Glyph> Glyphs => _glyphs.AsReadOnly();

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
    }

    private sealed class FakeCjkScriptGenerator : ICjkScriptGenerator
    {
        public Lexeme? LastLexeme { get; private set; }
        public string? LastScriptId { get; private set; }
        public string? LastWorldId { get; private set; }
        public GlyphStyle LastStyle { get; private set; }
        public AbstractionsCanonicalTick LastTick { get; private set; }

        public Glyph GenerateGlyph(Lexeme lexeme, string scriptId, string worldId, GlyphStyle style, AbstractionsCanonicalTick createdTick)
        {
            LastLexeme = lexeme;
            LastScriptId = scriptId;
            LastWorldId = worldId;
            LastStyle = style;
            LastTick = createdTick;

            return new Glyph
            {
                Id = "glyph_fake",
                LexemeId = lexeme.Id,
                ScriptId = scriptId,
                Radical = "WATER",
                PhoneticComponent = "LIN",
                Components = Array.Empty<string>(),
                GlyphCode = "U+E001",
                StrokeCount = 10,
                Style = style,
                SimplifiedFrom = null,
                CreatedTick = createdTick,
                RadicalPosition = RadicalPosition.Left,
                Variants = null
            };
        }

        public Glyph SimplifyGlyph(Glyph original, int targetStrokeCount, AbstractionsCanonicalTick createdTick)
        {
            throw new NotImplementedException();
        }
    }

    private static Lexeme CreateLexeme(string id, string languageId, string gloss, string phonology)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = gloss,
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = phonology,
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Fact]
    public async Task GenerateLatinFormAsync_creates_orthform_and_updates_lexeme()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();

        var lexeme = CreateLexeme("lex1", "lang_lat", "river", "linvaar");
        var lexRepo = new InMemoryLexemeRepository(new[] { lexeme });
        var orthRepo = new InMemoryOrthFormRepository();
        var glyphRepo = new InMemoryGlyphRepository();
        var generator = new FakeCjkScriptGenerator();

        var system = new OrthographySystem(
            world,
            store,
            clock,
            lexRepo,
            orthRepo,
            glyphRepo,
            generator);

        var orth = await system.GenerateLatinFormAsync(lexeme, "latin", tick: 42);

        Assert.Equal("lex1", orth.LexemeId);
        Assert.Equal("latin", orth.ScriptId);
        Assert.Equal("linvaar", orth.Surface);
        Assert.Equal(42, orth.CreatedTick.Value);

        var forms = orthRepo.Forms;
        Assert.Single(forms);
        Assert.Equal(orth.Id, forms[0].Id);

        var updatedLexemes = lexRepo.Lexemes;
        Assert.Single(updatedLexemes);
        Assert.Contains(orth.Id, updatedLexemes[0].OrthFormIds);
    }

    [Fact]
    public async Task GenerateCjkFormAsync_creates_glyph_and_updates_lexeme()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();

        var lexeme = CreateLexeme("lex_cjk", "lang_cjk", "test", "lin");
        var lexRepo = new InMemoryLexemeRepository(new[] { lexeme });
        var orthRepo = new InMemoryOrthFormRepository();
        var glyphRepo = new InMemoryGlyphRepository();
        var generator = new FakeCjkScriptGenerator();

        var system = new OrthographySystem(
            world,
            store,
            clock,
            lexRepo,
            orthRepo,
            glyphRepo,
            generator);

        var glyph = await system.GenerateCjkFormAsync(lexeme, "cjk_test", "world_orth", tick: 100);

        Assert.Equal("lex_cjk", glyph.LexemeId);
        Assert.Equal("cjk_test", glyph.ScriptId);
        Assert.Equal(100, glyph.CreatedTick.Value);

        Assert.Equal("lex_cjk", generator.LastLexeme?.Id);
        Assert.Equal("cjk_test", generator.LastScriptId);
        Assert.Equal("world_orth", generator.LastWorldId);
        Assert.Equal(GlyphStyle.Regular, generator.LastStyle);
        Assert.Equal(100, generator.LastTick.Value);

        var glyphs = glyphRepo.Glyphs;
        Assert.Single(glyphs);
        Assert.Equal(glyph.Id, glyphs[0].Id);

        var updatedLexemes = lexRepo.Lexemes;
        Assert.Single(updatedLexemes);
        Assert.Contains(glyph.Id, updatedLexemes[0].GlyphIds);
    }
}
