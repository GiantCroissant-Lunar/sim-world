using System.Text.Json;
using System.Runtime.CompilerServices;
using SimWorld.Abstractions;
using SimWorld.Species.Abstractions;
using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Readers;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Core.Causality;
using ISpeciesReader = SimWorld.Species.Abstractions.Readers.ISpeciesReader;
using Xunit;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using CultureModel = SimWorld.Culture.Abstractions.Culture;
using SettlementModel = SimWorld.Abstractions.Settlement.SettlementSummary;
using SpeciesModel = SimWorld.Species.Abstractions.Species;

namespace SimWorld.Tests.Unit.Causality;

/// <summary>
/// Integration tests for CausalityEngine with RulesEngineConditionEvaluator.
/// </summary>
public class CausalityEngineIntegrationTests
{
    private readonly TestWorldStateReader _worldStateReader;
    private readonly RulesEngineConditionEvaluator _conditionEvaluator;
    private readonly PropagationController _propagationController;
    private readonly CausalityEngine _engine;

    public CausalityEngineIntegrationTests()
    {
        _worldStateReader = new TestWorldStateReader();
        _conditionEvaluator = new RulesEngineConditionEvaluator();
        _propagationController = new PropagationController();
        _engine = new CausalityEngine(_propagationController, _conditionEvaluator, seed: 42);
    }

    [Fact]
    public async Task EvaluateAsync_WithConditionEvaluator_EvaluatesConditions()
    {
        // Add a rule with a condition that checks tick
        var rule = new CausalityRule
        {
            Id = "condition_test_rule",
            Name = "Condition Test Rule",
            TriggerEventType = "ConditionTest",
            TriggerDomainLayer = "Geology",
            TriggerCondition = "input.Tick >= 1000",
            EffectEventType = "ConditionEffect",
            EffectDomainLayer = "Climate",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental
        };
        _engine.AddRule(rule);

        // Create an event with tick >= 1000
        var triggerEvent = CreateTestEvent("ConditionTest", "Geology", tick: 1500);

        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        // Should trigger because tick >= 1000
        Assert.Contains(triggered, t => t.Rule.Id == "condition_test_rule");
    }

    [Fact]
    public async Task EvaluateAsync_WithConditionEvaluator_FiltersOnCondition()
    {
        // Add a rule with a condition that won't be met
        var rule = new CausalityRule
        {
            Id = "false_condition_rule",
            Name = "False Condition Rule",
            TriggerEventType = "FalseConditionTest",
            TriggerDomainLayer = "Geology",
            TriggerCondition = "input.Tick >= 10000", // Won't be met
            EffectEventType = "NeverTriggered",
            EffectDomainLayer = "Climate",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental
        };
        _engine.AddRule(rule);

        // Create an event with tick < 10000
        var triggerEvent = CreateTestEvent("FalseConditionTest", "Geology", tick: 500);

        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        // Should NOT trigger because tick < 10000
        Assert.DoesNotContain(triggered, t => t.Rule.Id == "false_condition_rule");
    }

    [Fact]
    public async Task EvaluateAsync_WithMultipleConditions_EvaluatesAll()
    {
        // Add two rules with different conditions
        var ruleA = new CausalityRule
        {
            Id = "multi_cond_rule_a",
            Name = "Multi Condition Rule A",
            TriggerEventType = "MultiCondTest",
            TriggerDomainLayer = "Geology",
            TriggerCondition = "input.EntityType == \"Region\"",
            EffectEventType = "EffectA",
            EffectDomainLayer = "Climate",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental
        };
        var ruleB = new CausalityRule
        {
            Id = "multi_cond_rule_b",
            Name = "Multi Condition Rule B",
            TriggerEventType = "MultiCondTest",
            TriggerDomainLayer = "Geology",
            TriggerCondition = "input.EntityType == \"Species\"", // Won't match
            EffectEventType = "EffectB",
            EffectDomainLayer = "Climate",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental
        };
        _engine.AddRule(ruleA);
        _engine.AddRule(ruleB);

        var triggerEvent = CreateTestEvent("MultiCondTest", "Geology", entityType: "Region");

        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        // Rule A should trigger, Rule B should not
        Assert.Contains(triggered, t => t.Rule.Id == "multi_cond_rule_a");
        Assert.DoesNotContain(triggered, t => t.Rule.Id == "multi_cond_rule_b");
    }

    [Fact]
    public async Task EvaluateAsync_WithComplexCondition_EvaluatesCorrectly()
    {
        var rule = new CausalityRule
        {
            Id = "complex_condition_rule",
            Name = "Complex Condition Rule",
            TriggerEventType = "ComplexTest",
            TriggerDomainLayer = "Climate",
            TriggerCondition = "input.DomainLayer == \"Climate\" && input.Tick > 500 && input.EntityId.Length > 0",
            EffectEventType = "ComplexEffect",
            EffectDomainLayer = "Species",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental
        };
        _engine.AddRule(rule);

        var triggerEvent = CreateTestEvent("ComplexTest", "Climate", entityId: "region_001", tick: 1000);

        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        Assert.Contains(triggered, t => t.Rule.Id == "complex_condition_rule");
    }

    [Fact]
    public async Task EvaluateAsync_WithNoConditionEvaluator_StillWorks()
    {
        // Create engine without condition evaluator
        var engineWithoutEvaluator = new CausalityEngine(_propagationController, seed: 42);

        var rule = new CausalityRule
        {
            Id = "no_evaluator_rule",
            Name = "No Evaluator Rule",
            TriggerEventType = "NoEvaluatorTest",
            TriggerDomainLayer = "Culture",
            TriggerCondition = "input.Tick > 0", // Will be ignored without evaluator
            EffectEventType = "NoEvaluatorEffect",
            EffectDomainLayer = "Political",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Social
        };
        engineWithoutEvaluator.AddRule(rule);

        var triggerEvent = CreateTestEvent("NoEvaluatorTest", "Culture", tick: 1000);

        var triggered = await engineWithoutEvaluator.EvaluateAsync(triggerEvent, _worldStateReader);

        // Should still trigger (condition is assumed true without evaluator)
        Assert.Contains(triggered, t => t.Rule.Id == "no_evaluator_rule");
    }

    private static WorldEvent CreateTestEvent(
        string eventType,
        string domainLayer,
        string? entityId = null,
        string? entityType = null,
        long tick = 1000,
        string? chainId = null)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = "test_world",
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = domainLayer,
            EntityType = entityType ?? "Region",
            EntityId = entityId ?? "region_001",
            PreviousHash = "prev_hash",
            Hash = "curr_hash",
            Payload = JsonDocument.Parse("{}"),
            CausalEventId = null,
            CausalChainId = chainId
        };
    }

    /// <summary>
    /// Simple test implementation of IWorldStateReader.
    /// </summary>
    private sealed class TestWorldStateReader : IWorldStateReader
    {
        public CanonicalTick Tick => new(1000);
        public string WorldId => "test_world";

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default) where T : class
            => Task.FromResult<T?>(default);

        public async IAsyncEnumerable<T> QueryAsync<T>(string collection, string? filter = null, [EnumeratorCancellation] CancellationToken ct = default) where T : class
        {
            await Task.CompletedTask;
            yield break;
        }

        public ISpeciesReader Species => new TestSpeciesReader();
        public ILanguageReader Languages => new TestLanguageReader();
        public ICultureReader Cultures => new TestCultureReader();
        public ISettlementReader Settlements => new TestSettlementReader();
        public IRegionReader Regions => new TestRegionReader();

        public Task<CanonicalScale> GetWorldScaleAsync(string worldId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(WorldScalePresets.EarthLike);
        }

        public Task<SimulationPhase> GetCurrentPhaseAsync(string worldId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(SimulationPhase.Geological);
        }
    }

    private sealed class TestSpeciesReader : ISpeciesReader
    {
        public Task<SpeciesModel?> GetByIdAsync(string speciesId, CancellationToken ct = default) => Task.FromResult<SpeciesModel?>(null);
        public async IAsyncEnumerable<SpeciesModel> GetExtantSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetExtinctSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetDescendantsAsync(string ancestorId, int maxDepth = 10, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetAncestryAsync(string speciesId, int maxDepth = 10, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetByHabitatAsync(string habitat, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetIntelligentSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestLanguageReader : ILanguageReader
    {
        public Task<LanguageModel?> GetByIdAsync(string languageId, CancellationToken ct = default) => Task.FromResult<LanguageModel?>(null);
        public async IAsyncEnumerable<LanguageModel> GetLivingLanguagesAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetExtinctLanguagesAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetDescendantsAsync(string protoLanguageId, int maxDepth = 10, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetAncestryAsync(string languageId, int maxDepth = 10, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetByFamilyAsync(string familyId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SimWorld.Language.Abstractions.Models.Lexeme> GetLexemesAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SimWorld.Language.Abstractions.Models.Lexeme> GetEtymologyAsync(string lexemeId, int maxDepth = 20, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(bool? livingOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestCultureReader : ICultureReader
    {
        public Task<CultureModel?> GetByIdAsync(string cultureId, CancellationToken ct = default) => Task.FromResult<CultureModel?>(null);
        public async IAsyncEnumerable<CultureModel> GetActiveAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetExtinctAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetDescendantsAsync(string parentCultureId, int maxDepth = 10, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetAncestryAsync(string cultureId, int maxDepth = 10, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetByTraitAsync(string trait, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetByLanguageAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestSettlementReader : ISettlementReader
    {
        public Task<SettlementModel?> GetByIdAsync(string settlementId, CancellationToken ct = default) => Task.FromResult<SettlementModel?>(null);
        public async IAsyncEnumerable<SettlementModel> GetActiveAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetAbandonedAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByTypeAsync(SimWorld.Abstractions.Settlement.SettlementType type, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetCapitalsAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<long> GetTotalPopulationAsync(CancellationToken ct = default) => Task.FromResult(0L);
        public Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestRegionReader : IRegionReader
    {
        public Task<Region?> GetByIdAsync(string regionId, CancellationToken ct = default) => Task.FromResult<Region?>(null);
        public async IAsyncEnumerable<Region> GetAllAsync([EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetByTypeAsync(RegionType type, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetChildrenAsync(string parentRegionId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetAncestryAsync(string regionId, int maxDepth = 10, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetNeighborsAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetByBiomeAsync(string biome, [EnumeratorCancellation] CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(RegionType? type = null, CancellationToken ct = default) => Task.FromResult(0);
    }
}
