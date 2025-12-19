using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using RulesEngine.Models;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Ecs;
using SimWorld.Time;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public sealed class PolicyEvaluationTests
{
    private sealed class NoOpEventStore : IEventStore
    {
        public Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
            => Task.FromResult(@event);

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

        public void Advance(long ticks = 1)
        {
            CurrentTick = CurrentTick + ticks;
        }
    }

    private sealed class RecordingSystem : BaseSystem
    {
        private readonly string _name;
        private readonly List<string> _log;

        public RecordingSystem(string name, SimulationWorld world, IEventStore eventStore, ICanonicalClock clock, List<string> log)
            : base(world, eventStore, clock)
        {
            _name = name;
            _log = log;
        }

        public override Task UpdateAsync(CancellationToken cancellationToken = default)
        {
            _log.Add(_name);
            return Task.CompletedTask;
        }
    }

    private static RulesEngine.RulesEngine CreateRulesEngine()
    {
        var assemblyDir = Path.GetDirectoryName(typeof(PolicyEvaluationTests).Assembly.Location)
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

    private static LanguageModel CreateLanguage(string family)
    {
        return new LanguageModel
        {
            Id = "lang_test",
            Name = "Test Language",
            Family = family,
            ParentLanguageId = null,
            BranchTick = AbstractionsCanonicalTick.FromLong(0),
            Phonemes = new PhonemeInventory
            {
                Consonants = new[] { "p" },
                Vowels = new[] { "a" },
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

    [Fact]
    public async Task EvolveLanguageAsync_triggers_sound_change_when_policy_matches()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var soundSystem = new RecordingSystem("sound", world, store, clock, log);
        var scriptSystem = new RecordingSystem("script", world, store, clock, log);
        var splitSystem = new RecordingSystem("split", world, store, clock, log);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            store,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var language = CreateLanguage("Elvish");
        var context = new WorldContext
        {
            WorldId = "world_test",
            Era = "Classical"
        };

        await orchestrator.EvolveLanguageAsync(language, context, tick: 10);

        Assert.Equal(new[] { "sound" }, log);
    }

    [Fact]
    public async Task EvolveLanguageAsync_does_not_trigger_systems_when_policies_do_not_match()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var soundSystem = new RecordingSystem("sound", world, store, clock, log);
        var scriptSystem = new RecordingSystem("script", world, store, clock, log);
        var splitSystem = new RecordingSystem("split", world, store, clock, log);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            store,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var language = CreateLanguage("Dwarvish");
        var context = new WorldContext
        {
            WorldId = "world_test",
            Era = "Modern",
            AverageGlyphStrokes = 8,
            LiteracyRate = 0.8,
            SeparationKm = 100,
            YearsSinceContact = 10
        };

        await orchestrator.EvolveLanguageAsync(language, context, tick: 10);

        Assert.Empty(log);
    }

    [Fact]
    public async Task EvolveLanguageAsync_triggers_multiple_systems_when_multiple_policies_match()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var soundSystem = new RecordingSystem("sound", world, store, clock, log);
        var scriptSystem = new RecordingSystem("script", world, store, clock, log);
        var splitSystem = new RecordingSystem("split", world, store, clock, log);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            store,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var language = CreateLanguage("Elvish");
        var context = new WorldContext
        {
            WorldId = "world_test",
            Era = "Classical",
            AverageGlyphStrokes = 20,
            LiteracyRate = 0.1,
            SeparationKm = 600,
            YearsSinceContact = 300
        };

        await orchestrator.EvolveLanguageAsync(language, context, tick: 10);

        Assert.Equal(new[] { "sound", "script", "split" }, log);
    }

    [Fact]
    public async Task EvolveLanguageAsync_triggers_sound_change_for_dwarvish_industrial_policy()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var soundSystem = new RecordingSystem("sound", world, store, clock, log);
        var scriptSystem = new RecordingSystem("script", world, store, clock, log);
        var splitSystem = new RecordingSystem("split", world, store, clock, log);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            store,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var language = CreateLanguage("Dwarvish");
        var context = new WorldContext
        {
            WorldId = "world_test",
            Era = "Industrial",
            AverageGlyphStrokes = 10,
            LiteracyRate = 0.5,
            SeparationKm = 100,
            YearsSinceContact = 50
        };

        await orchestrator.EvolveLanguageAsync(language, context, tick: 10);

        Assert.Equal(new[] { "sound" }, log);
    }

    [Fact]
    public async Task EvolveLanguageAsync_triggers_script_reform_for_modern_high_complexity_policy()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var soundSystem = new RecordingSystem("sound", world, store, clock, log);
        var scriptSystem = new RecordingSystem("script", world, store, clock, log);
        var splitSystem = new RecordingSystem("split", world, store, clock, log);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            store,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var language = CreateLanguage("Human");
        var context = new WorldContext
        {
            WorldId = "world_test",
            Era = "Modern",
            AverageGlyphStrokes = 20,
            LiteracyRate = 0.1,
            SeparationKm = 100,
            YearsSinceContact = 10
        };

        await orchestrator.EvolveLanguageAsync(language, context, tick: 10);

        Assert.Equal(new[] { "script" }, log);
    }

    [Fact]
    public async Task EvolveLanguageAsync_triggers_language_split_for_human_colonial_separation_policy()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var soundSystem = new RecordingSystem("sound", world, store, clock, log);
        var scriptSystem = new RecordingSystem("script", world, store, clock, log);
        var splitSystem = new RecordingSystem("split", world, store, clock, log);

        var rulesEngine = CreateRulesEngine();

        var orchestrator = new LanguageEvolutionSystem(
            world,
            store,
            clock,
            new BaseSystem[] { soundSystem, scriptSystem, splitSystem },
            rulesEngine);

        var language = CreateLanguage("Human");
        var context = new WorldContext
        {
            WorldId = "world_test",
            Era = "Colonial",
            AverageGlyphStrokes = 8,
            LiteracyRate = 0.8,
            SeparationKm = 1500,
            YearsSinceContact = 600
        };

        await orchestrator.EvolveLanguageAsync(language, context, tick: 10);

        Assert.Equal(new[] { "split" }, log);
    }
}
