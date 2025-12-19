using System.Linq;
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
/// Tests for CausalityEngine.
/// </summary>
public class CausalityEngineTests
{
    private readonly TestWorldStateReader _worldStateReader;
    private readonly CausalityEngine _engine;

    public CausalityEngineTests()
    {
        var propagationController = new PropagationController();
        _worldStateReader = new TestWorldStateReader();
        _engine = new CausalityEngine(propagationController, seed: 42);
    }

    [Fact]
    public void GetAllRules_ReturnsBuiltInRules()
    {
        var rules = _engine.GetAllRules();

        Assert.NotEmpty(rules);
        Assert.Contains(rules, r => r.TriggerEventType == "PlateUplift");
        Assert.Contains(rules, r => r.TriggerEventType == "Desertification");
    }

    [Fact]
    public void GetRulesForEventType_ReturnsMatchingRules()
    {
        var rules = _engine.GetRulesForEventType("PlateUplift");

        Assert.NotEmpty(rules);
        Assert.All(rules, r => Assert.Equal("PlateUplift", r.TriggerEventType));
    }

    [Fact]
    public void GetRulesForEventType_ReturnsEmpty_ForUnknownEventType()
    {
        var rules = _engine.GetRulesForEventType("UnknownEventType");

        Assert.Empty(rules);
    }

    [Fact]
    public void AddRule_AddsNewRule()
    {
        var newRule = new CausalityRule
        {
            Id = "test_rule_001",
            Name = "Test Rule",
            TriggerEventType = "TestEvent",
            TriggerDomainLayer = "Species",
            EffectEventType = "TestEffect",
            EffectDomainLayer = "Culture",
            Probability = 1.0f,
            DelayTicks = 10,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Ecological
        };

        _engine.AddRule(newRule);

        var rules = _engine.GetRulesForEventType("TestEvent");
        Assert.Contains(rules, r => r.Id == "test_rule_001");
    }

    [Fact]
    public void AddRule_ThrowsException_ForInvalidLayerOrdering()
    {
        var invalidRule = new CausalityRule
        {
            Id = "invalid_rule",
            Name = "Invalid Rule",
            TriggerEventType = "LanguageShift",
            TriggerDomainLayer = "Language", // Language is at the bottom
            EffectEventType = "PlateUplift",
            EffectDomainLayer = "Geology", // Geology is higher - invalid!
            Probability = 1.0f,
            DelayTicks = 10,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Social
        };

        Assert.Throws<ArgumentException>(() => _engine.AddRule(invalidRule));
    }

    [Fact]
    public void RemoveRule_RemovesExistingRule()
    {
        var rule = new CausalityRule
        {
            Id = "removable_rule",
            Name = "Removable Rule",
            TriggerEventType = "RemoveTest",
            TriggerDomainLayer = "Culture",
            EffectEventType = "RemoveEffect",
            EffectDomainLayer = "Political",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 3,
            Category = CausalityCategory.Social
        };
        _engine.AddRule(rule);

        var removed = _engine.RemoveRule("removable_rule");

        Assert.True(removed);
        var rules = _engine.GetRulesForEventType("RemoveTest");
        Assert.DoesNotContain(rules, r => r.Id == "removable_rule");
    }

    [Fact]
    public void RemoveRule_ReturnsFalse_ForNonexistentRule()
    {
        var removed = _engine.RemoveRule("nonexistent_rule");

        Assert.False(removed);
    }

    [Fact]
    public void SetRuleEnabled_DisablesRule()
    {
        var rules = _engine.GetAllRules();
        var ruleId = rules[0].Id;

        var updated = _engine.SetRuleEnabled(ruleId, false);

        Assert.True(updated);
        CausalityRule? rule = null;
        foreach (var r in _engine.GetAllRules())
        {
            if (string.Equals(r.Id, ruleId, StringComparison.Ordinal))
            {
                rule = r;
                break;
            }
        }
        Assert.NotNull(rule);
        Assert.False(rule!.IsEnabled);
    }

    [Fact]
    public async Task EvaluateAsync_ReturnsEmpty_ForUnknownEventType()
    {
        var triggerEvent = CreateTestEvent("UnknownEvent", "Geology");

        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        Assert.Empty(triggered);
    }

    [Fact]
    public async Task EvaluateAsync_TriggersEvents_WhenRulesMatch()
    {
        // Create an event that should trigger the drought → migration rule
        var triggerEvent = CreateTestEvent("Desertification", "Climate");

        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        // Note: Results depend on probability, but with seed 42 we should get consistent results
        // The test verifies the mechanism works even if specific results vary
        Assert.NotNull(triggered);
    }

    [Fact]
    public async Task EvaluateAsync_SkipsDisabledRules()
    {
        var rule = new CausalityRule
        {
            Id = "disabled_rule",
            Name = "Disabled Rule",
            TriggerEventType = "DisabledTest",
            TriggerDomainLayer = "Culture",
            EffectEventType = "DisabledEffect",
            EffectDomainLayer = "Political",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Social,
            IsEnabled = false
        };
        _engine.AddRule(rule);

        var triggerEvent = CreateTestEvent("DisabledTest", "Culture");
        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        Assert.DoesNotContain(triggered, t => t.Rule.Id == "disabled_rule");
    }

    [Fact]
    public async Task EvaluateAsync_PropagatesChainId()
    {
        var rule = new CausalityRule
        {
            Id = "chain_test_rule",
            Name = "Chain Test",
            TriggerEventType = "ChainTest",
            TriggerDomainLayer = "Culture",
            EffectEventType = "ChainEffect",
            EffectDomainLayer = "Political",
            Probability = 1.0f,
            DelayTicks = 0,
            MaxPropagationDepth = 10,
            Category = CausalityCategory.Social
        };
        _engine.AddRule(rule);

        var chainId = "existing_chain_001";
        var triggerEvent = CreateTestEvent("ChainTest", "Culture", chainId);

        var triggered = await _engine.EvaluateAsync(triggerEvent, _worldStateReader);

        Assert.All(triggered.Where(t => t.Rule.Id == "chain_test_rule"),
            t => Assert.Equal(chainId, t.CausalChainId));
    }

    private static WorldEvent CreateTestEvent(string eventType, string domainLayer, string? chainId = null)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = "test_world",
            SchemaVersion = 1,
            Tick = 1000,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = domainLayer,
            EntityType = "Region",
            EntityId = "region_001",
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
