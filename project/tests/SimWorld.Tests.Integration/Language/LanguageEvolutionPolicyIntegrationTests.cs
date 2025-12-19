using System;
using Plate.TimeDete.Time.Primitives;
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
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;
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
        _ = GlyphEvolvesFromEdgeTypeAnchor;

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

    private static ArangoGlyphRepository CreateGlyphRepository(ArangoDbContext context)
    {
        ILanguageModelMapper mapper = new LanguageModelMapper();
        return new ArangoGlyphRepository(context, mapper);
    }

    private static EventStore CreateEventStore(ArangoDbContext context)
    {
        var eventRepository = new EventRepository(context);
        return new EventStore(eventRepository);
    }

    private static Glyph CreateGlyph(string scriptId, string glyphCode, int strokeCount)
    {
        return new Glyph
        {
            Id = $"glyph_{Guid.NewGuid():N}",
            LexemeId = $"lex_{Guid.NewGuid():N}",
            ScriptId = scriptId,
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = Array.Empty<string>(),
            GlyphCode = glyphCode,
            StrokeCount = strokeCount,
            Style = GlyphStyle.Regular,
            SimplifiedFrom = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };
    }

    private static (Glyph Original1, Glyph Original2, Glyph Simplified1, Glyph Simplified2) CreateScenarioGlyphs(string scriptId)
    {
        var original1 = CreateGlyph(scriptId, glyphCode: "U+E001", strokeCount: 20);
        var original2 = CreateGlyph(scriptId, glyphCode: "U+E002", strokeCount: 18);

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

        return (original1, original2, simplified1, simplified2);
    }

    private static async Task PersistGlyphsAsync(ArangoGlyphRepository glyphRepo, Glyph original1, Glyph original2)
    {
        await glyphRepo.CreateAsync(original1);
        await glyphRepo.CreateAsync(original2);
    }

    private static ScriptReformSystem CreateScriptSystem(
        SimulationWorld world,
        IEventStore eventStore,
        CanonicalClock clock,
        ArangoGlyphRepository glyphRepo,
        IScriptReformEngine engine,
        string worldId,
        string languageId,
        string scriptId)
    {
        return new ScriptReformSystem(
            world,
            eventStore,
            clock,
            glyphRepo,
            engine,
            worldId,
            languageId,
            scriptId);
    }

    private static LanguageEvolutionSystem CreateOrchestrator(
        SimulationWorld world,
        IEventStore eventStore,
        CanonicalClock clock,
        BaseSystem soundSystem,
        BaseSystem scriptSystem,
        BaseSystem splitSystem,
        RulesEngine.RulesEngine rulesEngine)
    {
        return new LanguageEvolutionSystem(
            world,
            eventStore,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);
    }

    private static WorldContext CreateEvolutionContext(string worldId)
    {
        return new WorldContext
        {
            WorldId = worldId,
            Era = "Modern",
            AverageGlyphStrokes = 20,
            LiteracyRate = 0.1,
            SeparationKm = 100,
            YearsSinceContact = 10
        };
    }

    private static async Task AssertGlyphsAsync(
        ArangoGlyphRepository glyphRepo,
        string scriptId,
        IReadOnlyList<string> expectedIds,
        CancellationToken cancellationToken)
    {
        var glyphs = await glyphRepo.GetByScriptAsync(scriptId, cancellationToken);
        Assert.Equal(expectedIds.Count, glyphs.Count);

        foreach (var id in expectedIds)
        {
            Assert.Contains(glyphs, g => g.Id == id);
        }
    }

    private static void AssertEdges(ArangoDbContext context, (string FromId, string ToId) edge1, (string FromId, string ToId) edge2)
    {
        using var db = context.CreateDatabase();
        var edges = db.Query<GlyphEvolvesFromEdge>().ToList();

        Assert.Contains(edges, e => e.From == $"glyphs/{edge1.FromId}" && e.To == $"glyphs/{edge1.ToId}");
        Assert.Contains(edges, e => e.From == $"glyphs/{edge2.FromId}" && e.To == $"glyphs/{edge2.ToId}");
    }

    private static async Task AssertScriptReformEventAsync(
        IEventStore eventStore,
        string worldId,
        string languageId,
        string scriptId,
        string simplifiedId1,
        string simplifiedId2,
        string ancestorId1,
        string ancestorId2)
    {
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
        Assert.Contains(simplifiedId1, payloadSimplifiedIds);
        Assert.Contains(simplifiedId2, payloadSimplifiedIds);

        var ancestorIds = root.GetProperty("ancestorGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains(ancestorId1, ancestorIds);
        Assert.Contains(ancestorId2, ancestorIds);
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

    private static readonly GlyphEvolvesFromEdge GlyphEvolvesFromEdgeTypeAnchor = new();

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

        var glyphRepo = CreateGlyphRepository(context);
        var worldId = $"world_policy_script_{Guid.NewGuid():N}";
        var languageId = $"lang_policy_script_{Guid.NewGuid():N}";
        var scriptId = $"script_policy_{Guid.NewGuid():N}";

        var (original1, original2, simplified1, simplified2) = CreateScenarioGlyphs(scriptId);
        await PersistGlyphsAsync(glyphRepo, original1, original2);

        var engine = new FakeScriptReformEngine(new[] { simplified1, simplified2 });

        var eventStore = CreateEventStore(context);
        using var world = SimulationWorld.Create();
        var clock = new CanonicalClock();

        var soundSystem = new NoOpSystem(world, eventStore, clock);

        var scriptSystem = CreateScriptSystem(world, eventStore, clock, glyphRepo, engine, worldId, languageId, scriptId);

        var splitSystem = new NoOpSystem(world, eventStore, clock);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = CreateOrchestrator(world, eventStore, clock, soundSystem, scriptSystem, splitSystem, rulesEngine);

        var language = CreateSampleLanguage(languageId, family: "Human");

        var evolutionContext = CreateEvolutionContext(worldId);

        await orchestrator.EvolveLanguageAsync(language, evolutionContext, tick: 10);


        await AssertGlyphsAsync(
            glyphRepo,
            scriptId,
            expectedIds: new[] { original1.Id, original2.Id, simplified1.Id, simplified2.Id },
            cancellationToken: CancellationToken.None);

        AssertEdges(context, edge1: (simplified1.Id, original1.Id), edge2: (simplified2.Id, original2.Id));

        await AssertScriptReformEventAsync(
            eventStore,
            worldId,
            languageId,
            scriptId,
            simplifiedId1: simplified1.Id,
            simplifiedId2: simplified2.Id,
            ancestorId1: original1.Id,
            ancestorId2: original2.Id);
    }
}
