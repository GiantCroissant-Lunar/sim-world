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
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class LanguageSplitSystemTests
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

    private sealed class InMemoryLanguageRepository : ILanguageRepository
    {
        private readonly List<LanguageModel> _languages;

        public InMemoryLanguageRepository(IEnumerable<LanguageModel> languages)
        {
            _languages = new List<LanguageModel>(languages);
        }

        public IReadOnlyList<LanguageModel> Languages => _languages.AsReadOnly();

        public Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult<LanguageModel?>(_languages.FirstOrDefault(l => l.Id == id));

        public Task<IReadOnlyList<LanguageModel>> GetByFamilyAsync(string family, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<LanguageModel> result = _languages.Where(l => l.Family == family).ToList().AsReadOnly();
            return Task.FromResult(result);
        }

        public Task<LanguageModel> CreateAsync(LanguageModel language, CancellationToken cancellationToken = default)
        {
            _languages.Add(language);
            return Task.FromResult(language);
        }

        public Task UpdateAsync(LanguageModel language, CancellationToken cancellationToken = default)
        {
            var index = _languages.FindIndex(l => l.Id == language.Id);
            if (index >= 0)
            {
                _languages[index] = language;
            }

            return Task.CompletedTask;
        }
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

    private static LanguageModel CreateParentLanguage(string id)
    {
        return new LanguageModel
        {
            Id = id,
            Name = "Proto-Test",
            Family = "TestFamily",
            ParentLanguageId = null,
            BranchTick = AbstractionsCanonicalTick.FromLong(0),
            Phonemes = new PhonemeInventory
            {
                Consonants = new[] { "p", "t" },
                Vowels = new[] { "a", "i" },
                Diphthongs = Array.Empty<string>()
            },
            SyllableTemplates = new[]
            {
                new SyllableTemplate
                {
                    Pattern = "CV",
                    Weight = 1.0
                }
            },
            LexemeIds = Array.Empty<string>(),
            ScriptIds = Array.Empty<string>(),
            CultureId = "culture_test",
            Status = LanguageStatus.Living
        };
    }

    private static Lexeme CreateLexeme(string id, string languageId, string gloss)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = gloss,
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "aa",
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Fact]
    public async Task SplitLanguageAsync_creates_daughter_language_copies_lexemes_and_emits_event()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();

        var parent = CreateParentLanguage("lang_parent");
        var lex1 = CreateLexeme("lex1", "lang_parent", "river");
        var lex2 = CreateLexeme("lex2", "lang_parent", "stone");

        var langRepo = new InMemoryLanguageRepository(new[] { parent });
        var lexRepo = new InMemoryLexemeRepository(new[] { lex1, lex2 });

        var system = new LanguageSplitSystem(
            world,
            store,
            clock,
            langRepo,
            lexRepo,
            worldId: "world_split");

        var daughter = await system.SplitLanguageAsync(parent, tick: 123, reason: "Geographic separation");

        Assert.Equal(parent.Id, daughter.ParentLanguageId);
        Assert.Equal(123, daughter.BranchTick.Value);
        Assert.Equal(parent.Family, daughter.Family);

        var languages = langRepo.Languages;
        Assert.Equal(2, languages.Count);
        Assert.Contains(languages, l => l.Id == parent.Id);
        Assert.Contains(languages, l => l.Id == daughter.Id);

        Assert.Equal(2, daughter.LexemeIds.Count);
        Assert.All(daughter.LexemeIds, id => Assert.DoesNotContain(id, new[] { "lex1", "lex2" }));

        var allLexemes = lexRepo.Lexemes;
        Assert.Equal(4, allLexemes.Count);
        var daughterLexemes = allLexemes.Where(l => l.LanguageId == daughter.Id).ToList();
        Assert.Equal(2, daughterLexemes.Count);
        Assert.All(daughterLexemes, l => Assert.Equal(123, l.CreatedTick.Value));
        Assert.Contains(daughterLexemes, l => l.EtymologyId == "lex1");
        Assert.Contains(daughterLexemes, l => l.EtymologyId == "lex2");

        Assert.Single(store.AppendedEvents);
        var evt = store.AppendedEvents[0];
        Assert.Equal("LanguageSplit", evt.EventType);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Language", evt.EntityType);
        Assert.Equal(daughter.Id, evt.EntityId);
        Assert.Equal("world_split", evt.WorldId);
        Assert.Equal(123, evt.Tick);

        var root = evt.Payload.RootElement;
        Assert.Equal(parent.Id, root.GetProperty("parentLanguageId").GetString());
        Assert.Equal(daughter.Id, root.GetProperty("daughterLanguageId").GetString());
        Assert.Equal("Geographic separation", root.GetProperty("splitReason").GetString());
        Assert.Equal(2, root.GetProperty("inheritedLexemeCount").GetInt32());

        var inheritedIds = root.GetProperty("inheritedLexemeIds")
            .EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Equal(2, inheritedIds.Length);
        Assert.All(inheritedIds, id => Assert.Contains(id, daughter.LexemeIds));
    }
}
