using System;
using SimWorld.Time.Primitives;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using RulesEngine.Models;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Language.Abstractions.Mapping;
using SimWorld.Core.Services;
using SimWorld.Ecs;
using SimWorld.EventSourcing;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using SimWorld.Time;
using SimWorld.Time.Runtime;
using Xunit;
using AbstractionsCanonicalTick = SimWorld.Time.Primitives.CanonicalTick;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Tests.Integration.Language;

[Trait("Category", "Integration")]
public sealed class LanguageEvolutionPolicyIntegrationTests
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

    private static LanguageModel CreateSampleLanguage(string id, string family)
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
            Family = family,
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

    private static RulesEngine.RulesEngine CreateRulesEngine()
    {
        var assemblyDir = Path.GetDirectoryName(typeof(LanguageEvolutionPolicyIntegrationTests).Assembly.Location)
                         ?? Directory.GetCurrentDirectory();

        var rootDir = Path.GetFullPath(Path.Combine(assemblyDir, "..", "..", "..", "..", ".."));
        var policiesPath = Path.Combine(rootDir, "plugins", "SimWorld.Language", "Policies", "language-evolution-policies.json");

        var json = File.ReadAllText(policiesPath);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new JsonStringEnumConverter());

        var workflows = JsonSerializer.Deserialize<Workflow[]>(json, options) ?? Array.Empty<Workflow>();

        return new RulesEngine.RulesEngine(workflows);
    }

    private sealed class NoOpSystem : BaseSystem
    {
        public NoOpSystem(SimulationWorld world, IEventStore eventStore, ICanonicalClock clock)
            : base(world, eventStore, clock)
        {
        }

        public override Task UpdateAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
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

    [CollectionProperty(CollectionName = "glyph_evolves_from")]
    private sealed class GlyphEvolvesFromEdge
    {
        [DocumentProperty(Identifier = IdentifierType.Key)]
        public string Key { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
        public string From { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
        public string To { get; set; } = string.Empty;
    }

    [Fact]
    public async Task LanguageEvolutionSystem_triggers_SoundChangeSystem_for_industrial_policy_when_enabled()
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

        var worldId = $"world_policy_sound_{Guid.NewGuid():N}";
        var languageId = $"lang_policy_sound_{Guid.NewGuid():N}";
        var language = CreateSampleLanguage(languageId, family: "Dwarvish");
        await languageRepository.CreateAsync(language);

        var lexemeId = $"lex_policy_sound_{Guid.NewGuid():N}";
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
        var soundSystem = new SoundChangeSystem(
            world,
            eventStore,
            clock,
            lexemeRepository,
            soundEngine,
            worldId: worldId,
            languageId: languageId,
            rulesProvider: _ => Task.FromResult<IReadOnlyList<SoundChangeRule>>(rules));

        var scriptSystem = new NoOpSystem(world, eventStore, clock);
        var splitSystem = new NoOpSystem(world, eventStore, clock);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            eventStore,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var evolutionContext = new WorldContext
        {
            WorldId = worldId,
            Era = "Industrial",
            AverageGlyphStrokes = 8,
            LiteracyRate = 0.8,
            SeparationKm = 100,
            YearsSinceContact = 10
        };

        await orchestrator.EvolveLanguageAsync(language, evolutionContext, tick: 10);

        var updated = await lexemeRepository.GetAsync(lexemeId);
        Assert.NotNull(updated);
        Assert.Equal("gaga", updated!.AbstractPhonology);
        Assert.Contains("rule_k_to_g", updated.DerivationHistory);

        var query = new EventQuery
        {
            WorldId = worldId,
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
    public async Task LanguageEvolutionSystem_triggers_ScriptReformSystem_for_modern_high_complexity_policy_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureLanguageCollections(context);

        ILanguageModelMapper mapper = new LanguageModelMapper();
        var glyphRepo = new ArangoGlyphRepository(context, mapper);

        var worldId = $"world_policy_script_{Guid.NewGuid():N}";
        var languageId = $"lang_policy_script_{Guid.NewGuid():N}";
        var scriptId = $"script_policy_{Guid.NewGuid():N}";

        var original1 = new Glyph
        {
            Id = $"glyph_{Guid.NewGuid():N}",
            LexemeId = $"lex_{Guid.NewGuid():N}",
            ScriptId = scriptId,
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = Array.Empty<string>(),
            GlyphCode = "U+E001",
            StrokeCount = 20,
            Style = GlyphStyle.Regular,
            SimplifiedFrom = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };

        var original2 = new Glyph
        {
            Id = $"glyph_{Guid.NewGuid():N}",
            LexemeId = $"lex_{Guid.NewGuid():N}",
            ScriptId = scriptId,
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = Array.Empty<string>(),
            GlyphCode = "U+E002",
            StrokeCount = 18,
            Style = GlyphStyle.Regular,
            SimplifiedFrom = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };

        await glyphRepo.CreateAsync(original1);
        await glyphRepo.CreateAsync(original2);

        var simplified1 = original1 with
        {
            Id = $"glyph_simpl_{Guid.NewGuid():N}",
            StrokeCount = 10,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = original1.Id
        };

        var simplified2 = original2 with
        {
            Id = $"glyph_simpl_{Guid.NewGuid():N}",
            StrokeCount = 9,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = original2.Id
        };

        var engine = new FakeScriptReformEngine(new[] { simplified1, simplified2 });

        var eventRepository = new EventRepository(context);
        var eventStore = new EventStore(eventRepository);
        using var world = SimulationWorld.Create();
        var clock = new CanonicalClock();

        var soundSystem = new NoOpSystem(world, eventStore, clock);

        var scriptSystem = new ScriptReformSystem(
            world,
            eventStore,
            clock,
            glyphRepo,
            engine,
            worldId,
            languageId,
            scriptId);

        var splitSystem = new NoOpSystem(world, eventStore, clock);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            eventStore,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var language = CreateSampleLanguage(languageId, family: "Human");

        var evolutionContext = new WorldContext
        {
            WorldId = worldId,
            Era = "Modern",
            AverageGlyphStrokes = 20,
            LiteracyRate = 0.1,
            SeparationKm = 100,
            YearsSinceContact = 10
        };

        await orchestrator.EvolveLanguageAsync(language, evolutionContext, tick: 10);

        var glyphs = await glyphRepo.GetByScriptAsync(scriptId, CancellationToken.None);
        Assert.Equal(4, glyphs.Count);

        var simplifiedIds = new[] { simplified1.Id, simplified2.Id };
        var baseIds = new[] { original1.Id, original2.Id };

        foreach (var id in simplifiedIds)
        {
            Assert.Contains(glyphs, g => g.Id == id);
        }

        foreach (var id in baseIds)
        {
            Assert.Contains(glyphs, g => g.Id == id);
        }

        using (var db = context.CreateDatabase())
        {
            var from1 = $"glyphs/{simplified1.Id}";
            var to1 = $"glyphs/{original1.Id}";
            var from2 = $"glyphs/{simplified2.Id}";
            var to2 = $"glyphs/{original2.Id}";

            var edges = db.Query<GlyphEvolvesFromEdge>().ToList();

            Assert.Contains(edges, e => e.From == from1 && e.To == to1);
            Assert.Contains(edges, e => e.From == from2 && e.To == to2);
        }

        var query = new EventQuery
        {
            WorldId = worldId,
            FromTick = null,
            ToTick = null,
            DomainLayer = "Language",
            EntityType = "Script",
            EntityId = scriptId,
            EventTypes = new[] { "ScriptReform" }
        };

        var events = await eventStore.QueryEvents(query, CancellationToken.None);
        var evt = Assert.Single(events);
        Assert.Equal("ScriptReform", evt.EventType);
        Assert.Equal(worldId, evt.WorldId);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Script", evt.EntityType);
        Assert.Equal(scriptId, evt.EntityId);

        var root = evt.Payload.RootElement;
        Assert.Equal(languageId, root.GetProperty("languageId").GetString());
        Assert.Equal(scriptId, root.GetProperty("scriptId").GetString());

        var payloadSimplifiedIds = root.GetProperty("simplifiedGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains(simplified1.Id, payloadSimplifiedIds);
        Assert.Contains(simplified2.Id, payloadSimplifiedIds);

        var ancestorIds = root.GetProperty("ancestorGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains(original1.Id, ancestorIds);
        Assert.Contains(original2.Id, ancestorIds);
    }
}
