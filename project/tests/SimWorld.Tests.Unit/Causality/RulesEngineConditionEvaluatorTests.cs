using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Species.Abstractions;
using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Readers;
using SimWorld.Abstractions.Space;
using SimWorld.Time.Primitives;
using SimWorld.Core.Causality;
using ISpeciesReader = SimWorld.Species.Abstractions.Readers.ISpeciesReader;
using Xunit;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using CultureModel = SimWorld.Culture.Abstractions.Culture;
using SettlementModel = SimWorld.Abstractions.Settlement.SettlementSummary;
using SpeciesModel = SimWorld.Species.Abstractions.Species;

namespace SimWorld.Tests.Unit.Causality;

/// <summary>
/// Tests for RulesEngineConditionEvaluator.
/// </summary>
public class RulesEngineConditionEvaluatorTests
{
    private readonly RulesEngineConditionEvaluator _evaluator;
    private readonly TestWorldStateReader _worldStateReader;

    public RulesEngineConditionEvaluatorTests()
    {
        _evaluator = new RulesEngineConditionEvaluator();
        _worldStateReader = new TestWorldStateReader();
    }

    [Fact]
    public async Task EvaluateAsync_ReturnsTrue_WhenNoCondition()
    {
        var rule = CreateRule("test_rule", null);
        var evt = CreateEvent("TestEvent", "Geology", "{}");

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.True(result);
    }

    [Fact]
    public async Task EvaluateAsync_ReturnsTrue_WhenEmptyCondition()
    {
        var rule = CreateRule("test_rule", "");
        var evt = CreateEvent("TestEvent", "Geology", "{}");

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.True(result);
    }

    [Fact]
    public async Task EvaluateAsync_EvaluatesSimpleCondition_True()
    {
        // Simple condition checking entity ID
        var rule = CreateRule("test_rule", "input.EntityId == \"region_001\"");
        var evt = CreateEvent("TestEvent", "Geology", "{}", "region_001");

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.True(result);
    }

    [Fact]
    public async Task EvaluateAsync_EvaluatesSimpleCondition_False()
    {
        // Condition that won't match
        var rule = CreateRule("test_rule", "input.EntityId == \"region_999\"");
        var evt = CreateEvent("TestEvent", "Geology", "{}", "region_001");

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.False(result);
    }

    [Fact]
    public async Task EvaluateAsync_EvaluatesTickCondition()
    {
        var rule = CreateRule("test_rule", "input.Tick > 500");
        var evt = CreateEvent("TestEvent", "Geology", "{}", tick: 1000);

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.True(result);
    }

    [Fact]
    public async Task EvaluateAsync_EvaluatesDomainLayerCondition()
    {
        var rule = CreateRule("test_rule", "input.DomainLayer == \"Climate\"");
        var evt = CreateEvent("TestEvent", "Climate", "{}");

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.True(result);
    }

    [Fact]
    public async Task EvaluateAsync_ReturnsFalse_OnInvalidExpression()
    {
        // Invalid expression syntax should return false (fail closed)
        var rule = CreateRule("test_rule", "this is not valid syntax!!!@#$");
        var evt = CreateEvent("TestEvent", "Geology", "{}");

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.False(result);
    }

    [Fact]
    public async Task EvaluateAsync_EvaluatesComplexCondition()
    {
        var rule = CreateRule("test_rule", "input.Tick >= 1000 && input.EntityType == \"Region\"");
        var evt = CreateEvent("TestEvent", "Geology", "{}", entityType: "Region", tick: 1000);

        var result = await _evaluator.EvaluateAsync(rule, evt, _worldStateReader);

        Assert.True(result);
    }

    [Fact]
    public void RegisterRule_AddsRuleToEngine()
    {
        var rule = CreateRule("register_test", "input.Tick > 0");

        // Should not throw
        _evaluator.RegisterRule(rule);
    }

    [Fact]
    public void RegisterRule_IgnoresRulesWithNoCondition()
    {
        var rule = CreateRule("no_condition_rule", null);

        // Should not throw
        _evaluator.RegisterRule(rule);
    }

    [Fact]
    public void UnregisterRule_RemovesRule()
    {
        var rule = CreateRule("unregister_test", "input.Tick > 0");
        _evaluator.RegisterRule(rule);

        // Should not throw
        _evaluator.UnregisterRule("unregister_test");
    }

    [Fact]
    public void UnregisterRule_HandlesNonexistentRule()
    {
        // Should not throw
        _evaluator.UnregisterRule("nonexistent_rule");
    }

    private static CausalityRule CreateRule(string id, string? condition)
    {
        return new CausalityRule
        {
            Id = id,
            Name = $"Test Rule {id}",
            TriggerEventType = "TestEvent",
            TriggerDomainLayer = "Geology",
            TriggerCondition = condition,
            EffectEventType = "TestEffect",
            EffectDomainLayer = "Climate",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental
        };
    }

    private static WorldEvent CreateEvent(
        string eventType,
        string domainLayer,
        string payloadJson,
        string? entityId = null,
        string? entityType = null,
        long tick = 1000)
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
            Payload = JsonDocument.Parse(payloadJson),
            CausalEventId = null,
            CausalChainId = null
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

        public async IAsyncEnumerable<T> QueryAsync<T>(string collection, string? filter = null, CancellationToken ct = default) where T : class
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
        public async IAsyncEnumerable<SpeciesModel> GetExtantSpeciesAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetExtinctSpeciesAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetDescendantsAsync(string ancestorId, int maxDepth = 10, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetAncestryAsync(string speciesId, int maxDepth = 10, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetByHabitatAsync(string habitat, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SpeciesModel> GetIntelligentSpeciesAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestLanguageReader : ILanguageReader
    {
        public Task<LanguageModel?> GetByIdAsync(string languageId, CancellationToken ct = default) => Task.FromResult<LanguageModel?>(null);
        public async IAsyncEnumerable<LanguageModel> GetLivingLanguagesAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetExtinctLanguagesAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetDescendantsAsync(string protoLanguageId, int maxDepth = 10, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetAncestryAsync(string languageId, int maxDepth = 10, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetByFamilyAsync(string familyId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<LanguageModel> GetByRegionAsync(string regionId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SimWorld.Language.Abstractions.Models.Lexeme> GetLexemesAsync(string languageId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SimWorld.Language.Abstractions.Models.Lexeme> GetEtymologyAsync(string lexemeId, int maxDepth = 20, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(bool? livingOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestCultureReader : ICultureReader
    {
        public Task<CultureModel?> GetByIdAsync(string cultureId, CancellationToken ct = default) => Task.FromResult<CultureModel?>(null);
        public async IAsyncEnumerable<CultureModel> GetActiveAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetExtinctAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetDescendantsAsync(string parentCultureId, int maxDepth = 10, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetAncestryAsync(string cultureId, int maxDepth = 10, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetByRegionAsync(string regionId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetByTraitAsync(string trait, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<CultureModel> GetByLanguageAsync(string languageId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestSettlementReader : ISettlementReader
    {
        public Task<SettlementModel?> GetByIdAsync(string settlementId, CancellationToken ct = default) => Task.FromResult<SettlementModel?>(null);
        public async IAsyncEnumerable<SettlementModel> GetActiveAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetAbandonedAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByTypeAsync(SimWorld.Abstractions.Settlement.SettlementType type, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetCapitalsAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<long> GetTotalPopulationAsync(CancellationToken ct = default) => Task.FromResult(0L);
        public Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class TestRegionReader : IRegionReader
    {
        public Task<Region?> GetByIdAsync(string regionId, CancellationToken ct = default) => Task.FromResult<Region?>(null);
        public async IAsyncEnumerable<Region> GetAllAsync(CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetByTypeAsync(RegionType type, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetChildrenAsync(string parentRegionId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetAncestryAsync(string regionId, int maxDepth = 10, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetNeighborsAsync(string regionId, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public async IAsyncEnumerable<Region> GetByBiomeAsync(string biome, CancellationToken ct = default) { await Task.CompletedTask; yield break; }
        public Task<int> CountAsync(RegionType? type = null, CancellationToken ct = default) => Task.FromResult(0);
    }
}
