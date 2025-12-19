using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Language.Abstractions.Mapping;
using SimWorld.Core.Services;
using SimWorld.Ecs;
using SimWorld.EventSourcing;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using SimWorld.Time.Runtime;
using Xunit;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Tests.Integration.Language;

[Trait("Category", "Integration")]
public sealed class LanguageEvolutionIntegrationTests
{
    private static bool IntegrationEnabled =>
        string.Equals(
            Environment.GetEnvironmentVariable("SIMWORLD_ENABLE_ARANGO_TESTS"),
            "1",
            StringComparison.OrdinalIgnoreCase);

    private static ArangoDbOptions CreateOptions(string? databaseOverride = null)
    {
        var url = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_URL") ?? "http://localhost:8529";
        var database = databaseOverride
                       ?? Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_DATABASE")
                       ?? "simworld";
        var username = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_USERNAME") ?? "root";
        var password = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_PASSWORD") ?? "simworld_dev";

        return new ArangoDbOptions
        {
            Url = url,
            Database = database,
            Username = username,
            Password = password
        };
    }

    private static void EnsureLanguageCollections(ArangoDbContext context)
    {
        using var db = context.CreateDatabase();

        EnsureCollectionExists(db, "languages");
        EnsureCollectionExists(db, "lexemes");
        EnsureCollectionExists(db, "orth_forms");
        EnsureCollectionExists(db, "glyphs");
        EnsureCollectionExists(db, "lexeme_derives_from");
        EnsureCollectionExists(db, "orthform_of");
        EnsureCollectionExists(db, "glyph_evolves_from");
        EnsureCollectionExists(db, "events");
        EnsureCollectionExists(db, "worlds");
    }

    private static void EnsureCollectionExists(IArangoDatabase db, string name)
    {
        try
        {
            db.CreateCollection(name);
        }
        catch (ArangoServerException ex)
        {
            if (!ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                && !ex.Message.Contains("duplicate name", StringComparison.OrdinalIgnoreCase))
            {
                throw;
            }
        }
    }

    private static LanguageModel CreateSampleLanguage(string id)
    {
        var phonemes = new PhonemeInventory
        {
            Consonants = new[] { "k" },
            Vowels = new[] { "a" },
            Diphthongs = Array.Empty<string>()
        };

        var templates = new[]
        {
            new SyllableTemplate
            {
                Pattern = "CV",
                Weight = 1.0
            }
        };

        return new LanguageModel
        {
            Id = id,
            Name = "Test Language",
            Family = "TestFamily",
            ParentLanguageId = null,
            BranchTick = AbstractionsCanonicalTick.FromLong(0),
            Phonemes = phonemes,
            SyllableTemplates = templates,
            LexemeIds = Array.Empty<string>(),
            ScriptIds = Array.Empty<string>(),
            CultureId = "culture_test",
            Status = LanguageStatus.Living
        };
    }

    private static Lexeme CreateSampleLexeme(string id, string languageId, string abstractPhonology)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = "test",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = abstractPhonology,
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Fact]
    public async Task SoundChangeSystem_and_ArangoRepositories_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureLanguageCollections(context);

        ILanguageModelMapper mapper = new LanguageModelMapper();
        var languageRepository = new ArangoLanguageRepository(context, mapper);
        var lexemeRepository = new ArangoLexemeRepository(context, mapper);

        var languageId = $"lang_evo_{Guid.NewGuid():N}";
        var language = CreateSampleLanguage(languageId);
        await languageRepository.CreateAsync(language);

        var lexemeId = $"lex_evo_{Guid.NewGuid():N}";
        var lexeme = CreateSampleLexeme(lexemeId, languageId, "kaka");
        await lexemeRepository.CreateAsync(lexeme);

        var eventRepository = new EventRepository(context);
        var eventStore = new EventStore(eventRepository);
        using var world = SimulationWorld.Create();
        var clock = new CanonicalClock();

        var rules = new List<SoundChangeRule>
        {
            new SoundChangeRule
            {
                Id = "rule_k_to_g",
                Name = "k to g",
                Pattern = "k",
                Replacement = "g",
                EnvironmentBefore = null,
                EnvironmentAfter = null,
                Probability = 1.0f
            }
        };

        var soundEngine = new SoundChangeEngine(new Random(42));
        var system = new SoundChangeSystem(
            world,
            eventStore,
            clock,
            lexemeRepository,
            soundEngine,
            worldId: "world_evo",
            languageId: languageId,
            rulesProvider: _ => Task.FromResult<IReadOnlyList<SoundChangeRule>>(rules));

        await system.UpdateAsync(CancellationToken.None);

        var updated = await lexemeRepository.GetAsync(lexemeId);
        Assert.NotNull(updated);
        Assert.Equal("gaga", updated!.AbstractPhonology);
        Assert.Contains("rule_k_to_g", updated.DerivationHistory);

        var query = new EventQuery
        {
            WorldId = "world_evo",
            FromTick = null,
            ToTick = null,
            DomainLayer = "Language",
            EntityType = "Language",
            EntityId = languageId,
            EventTypes = new[] { "SoundShift" }
        };

        var events = await eventStore.QueryEvents(query, CancellationToken.None);
        var soundShift = Assert.Single(events);
        Assert.Equal("SoundShift", soundShift.EventType);
    }

    [Fact]
    public async Task LanguageSplit_and_EtymologyService_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureLanguageCollections(context);

        ILanguageModelMapper mapper = new LanguageModelMapper();
        var languageRepository = new ArangoLanguageRepository(context, mapper);
        var lexemeRepository = new ArangoLexemeRepository(context, mapper);
        var etymologyService = new ArangoEtymologyService(context, mapper);

        var parentLanguageId = $"lang_parent_{Guid.NewGuid():N}";
        var parentLanguage = CreateSampleLanguage(parentLanguageId);
        await languageRepository.CreateAsync(parentLanguage);

        var parentLexemeId = $"lex_parent_{Guid.NewGuid():N}";
        var parentLexeme = CreateSampleLexeme(parentLexemeId, parentLanguageId, "riv");
        await lexemeRepository.CreateAsync(parentLexeme);

        var eventRepository = new EventRepository(context);
        var eventStore = new EventStore(eventRepository);
        using var world = SimulationWorld.Create();
        var clock = new CanonicalClock();

        var splitSystem = new LanguageSplitSystem(
            world,
            eventStore,
            clock,
            languageRepository,
            lexemeRepository,
            worldId: "world_split");

        var daughter = await splitSystem.SplitLanguageAsync(parentLanguage, tick: 100, reason: "IntegrationTest", cancellationToken: CancellationToken.None);

        var daughterLexemes = await lexemeRepository.GetByLanguageAsync(daughter.Id);
        var daughterLexeme = Assert.Single(daughterLexemes);
        Assert.Equal(parentLexemeId, daughterLexeme.EtymologyId);

        var chain = await etymologyService.GetEtymologyChainAsync(daughterLexeme.Id, CancellationToken.None);

        Assert.Collection(
            chain,
            l => Assert.Equal(daughterLexeme.Id, l.Id),
            l => Assert.Equal(parentLexemeId, l.Id));
    }
}
