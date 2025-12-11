using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Readers;

namespace SimWorld.Core.Causality;

/// <summary>
/// Engine that evaluates causality rules to determine when events trigger other events.
/// Implements RFC-010 cross-layer causality.
/// </summary>
public sealed class CausalityEngine : ICausalityEngine
{
    private readonly Dictionary<string, List<CausalityRule>> _rulesByTrigger = new();
    private readonly Dictionary<string, CausalityRule> _rulesById = new();
    private readonly IPropagationController _propagationController;
    private readonly IConditionEvaluator? _conditionEvaluator;
    private readonly Random _random;
    private readonly ILogger<CausalityEngine>? _logger;

    /// <summary>
    /// Creates a new CausalityEngine.
    /// </summary>
    public CausalityEngine(
        IPropagationController propagationController,
        ILogger<CausalityEngine>? logger = null,
        int? seed = null)
        : this(propagationController, null, logger, seed)
    {
    }

    /// <summary>
    /// Creates a new CausalityEngine with condition evaluator support.
    /// </summary>
    public CausalityEngine(
        IPropagationController propagationController,
        IConditionEvaluator? conditionEvaluator,
        ILogger<CausalityEngine>? logger = null,
        int? seed = null)
    {
        _propagationController = propagationController ?? throw new ArgumentNullException(nameof(propagationController));
        _conditionEvaluator = conditionEvaluator;
        _logger = logger;
        _random = seed.HasValue ? new Random(seed.Value) : new Random();

        // Register built-in rules
        RegisterBuiltInRules();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TriggeredEvent>> EvaluateAsync(
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(worldState);

        var triggered = new List<TriggeredEvent>();

        if (!_rulesByTrigger.TryGetValue(trigger.EventType, out var rules))
        {
            return triggered;
        }

        // Determine chain ID and depth
        var chainId = trigger.CausalChainId ?? Guid.NewGuid().ToString("N");
        var depth = GetChainDepth(trigger);

        foreach (var rule in rules)
        {
            ct.ThrowIfCancellationRequested();

            if (!rule.IsEnabled)
            {
                continue;
            }

            // Check propagation limits
            if (!_propagationController.ShouldContinue(chainId, depth))
            {
                _logger?.LogDebug("Propagation stopped for chain {ChainId} at depth {Depth}", chainId, depth);
                break;
            }

            // Check rule's specific depth limit
            if (depth >= rule.MaxPropagationDepth)
            {
                _logger?.LogDebug("Rule {RuleId} skipped - chain depth {Depth} exceeds rule max {MaxDepth}",
                    rule.Id, depth, rule.MaxPropagationDepth);
                continue;
            }

            // Probability check
            if (_random.NextDouble() > rule.Probability)
            {
                _logger?.LogDebug("Rule {RuleId} skipped - probability check failed", rule.Id);
                continue;
            }

            // Condition check
            if (!await EvaluateConditionAsync(rule, trigger, worldState, ct).ConfigureAwait(false))
            {
                _logger?.LogDebug("Rule {RuleId} skipped - condition not met", rule.Id);
                continue;
            }

            // Generate triggered event
            var effect = GenerateTriggeredEvent(rule, trigger, chainId, depth);
            triggered.Add(effect);

            _propagationController.RecordEvent(chainId);

            _logger?.LogInformation("Rule {RuleId} fired: {TriggerType} → {EffectType}",
                rule.Id, trigger.EventType, rule.EffectEventType);
        }

        return triggered;
    }

    /// <inheritdoc />
    public IReadOnlyList<CausalityRule> GetRulesForEventType(string eventType)
    {
        return _rulesByTrigger.TryGetValue(eventType, out var rules)
            ? rules.AsReadOnly()
            : Array.Empty<CausalityRule>();
    }

    /// <inheritdoc />
    public IReadOnlyList<CausalityRule> GetAllRules()
    {
        return _rulesById.Values.ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public void AddRule(CausalityRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        // Validate layer ordering (RFC-010 §3.2)
        if (!IsValidLayerOrdering(rule.TriggerDomainLayer, rule.EffectDomainLayer))
        {
            throw new ArgumentException(
                $"Invalid layer ordering: {rule.TriggerDomainLayer} cannot cause events in {rule.EffectDomainLayer}. " +
                "Events can only flow from higher layers to lower layers.",
                nameof(rule));
        }

        _rulesById[rule.Id] = rule;

        if (!_rulesByTrigger.TryGetValue(rule.TriggerEventType, out var rules))
        {
            rules = new List<CausalityRule>();
            _rulesByTrigger[rule.TriggerEventType] = rules;
        }

        // Remove existing rule with same ID if present
        rules.RemoveAll(r => r.Id == rule.Id);
        rules.Add(rule);

        _logger?.LogDebug("Added causality rule {RuleId}: {TriggerType} → {EffectType}",
            rule.Id, rule.TriggerEventType, rule.EffectEventType);
    }

    /// <inheritdoc />
    public bool RemoveRule(string ruleId)
    {
        if (!_rulesById.Remove(ruleId, out var rule))
        {
            return false;
        }

        if (_rulesByTrigger.TryGetValue(rule.TriggerEventType, out var rules))
        {
            rules.RemoveAll(r => r.Id == ruleId);
        }

        _logger?.LogDebug("Removed causality rule {RuleId}", ruleId);
        return true;
    }

    /// <inheritdoc />
    public bool SetRuleEnabled(string ruleId, bool enabled)
    {
        if (!_rulesById.TryGetValue(ruleId, out var rule))
        {
            return false;
        }

        var updatedRule = rule with { IsEnabled = enabled };
        _rulesById[ruleId] = updatedRule;

        // Update in trigger list
        if (_rulesByTrigger.TryGetValue(rule.TriggerEventType, out var rules))
        {
            var index = rules.FindIndex(r => r.Id == ruleId);
            if (index >= 0)
            {
                rules[index] = updatedRule;
            }
        }

        _logger?.LogDebug("Set causality rule {RuleId} enabled={Enabled}", ruleId, enabled);
        return true;
    }

    /// <inheritdoc />
    public async Task<int> GetChainDepthAsync(
        WorldEvent evt,
        Func<string, CancellationToken, Task<WorldEvent?>> eventLookup,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(evt);
        ArgumentNullException.ThrowIfNull(eventLookup);

        if (string.IsNullOrEmpty(evt.CausalEventId))
        {
            return 0;
        }

        var depth = 0;
        var currentEventId = evt.CausalEventId;
        var visited = new HashSet<string>(StringComparer.Ordinal);

        while (!string.IsNullOrEmpty(currentEventId) && depth < 1000)
        {
            ct.ThrowIfCancellationRequested();

            if (!visited.Add(currentEventId))
            {
                _logger?.LogWarning("Circular reference detected in causal chain at event {EventId}", currentEventId);
                break;
            }

            var parentEvent = await eventLookup(currentEventId, ct).ConfigureAwait(false);
            if (parentEvent is null)
            {
                _logger?.LogDebug("Causal parent event {EventId} not found, stopping depth calculation", currentEventId);
                break;
            }

            depth++;
            currentEventId = parentEvent.CausalEventId;
        }

        return depth;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorldEvent>> GetCausalChainAsync(
        WorldEvent evt,
        Func<string, CancellationToken, Task<WorldEvent?>> eventLookup,
        int maxDepth = 100,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(evt);
        ArgumentNullException.ThrowIfNull(eventLookup);

        if (maxDepth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDepth), "Max depth must be non-negative.");
        }

        var chain = new List<WorldEvent>();

        if (string.IsNullOrEmpty(evt.CausalEventId))
        {
            return chain;
        }

        var currentEventId = evt.CausalEventId;
        var visited = new HashSet<string>(StringComparer.Ordinal);

        while (!string.IsNullOrEmpty(currentEventId) && chain.Count < maxDepth)
        {
            ct.ThrowIfCancellationRequested();

            if (!visited.Add(currentEventId))
            {
                _logger?.LogWarning("Circular reference detected in causal chain at event {EventId}", currentEventId);
                break;
            }

            var parentEvent = await eventLookup(currentEventId, ct).ConfigureAwait(false);
            if (parentEvent is null)
            {
                _logger?.LogDebug("Causal parent event {EventId} not found, stopping chain traversal", currentEventId);
                break;
            }

            chain.Add(parentEvent);
            currentEventId = parentEvent.CausalEventId;
        }

        return chain;
    }

    private static int GetChainDepth(WorldEvent evt)
    {
        // Simple heuristic for use during evaluation when we don't have event lookup.
        // For accurate depth, use GetChainDepthAsync with an event lookup function.
        return evt.CausalEventId == null ? 0 : 1;
    }

    private async Task<bool> EvaluateConditionAsync(
        CausalityRule rule,
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct)
    {
        // If no condition, always true
        if (string.IsNullOrEmpty(rule.TriggerCondition))
        {
            return true;
        }

        // If we have a condition evaluator, use it
        if (_conditionEvaluator != null)
        {
            return await _conditionEvaluator.EvaluateAsync(rule, trigger, worldState, ct).ConfigureAwait(false);
        }

        // No condition evaluator - log warning and return true (permissive fallback)
        _logger?.LogDebug("No condition evaluator configured for rule {RuleId}, assuming condition is met", rule.Id);
        return true;
    }

    private TriggeredEvent GenerateTriggeredEvent(
        CausalityRule rule,
        WorldEvent trigger,
        string chainId,
        int currentDepth)
    {
        // Generate a basic payload based on the rule
        var payload = new
        {
            triggeredBy = trigger.Id,
            ruleId = rule.Id,
            ruleName = rule.Name,
            triggerEventType = trigger.EventType,
            triggerEntityId = trigger.EntityId
        };

        return new TriggeredEvent
        {
            Rule = rule,
            EventType = rule.EffectEventType,
            DomainLayer = rule.EffectDomainLayer,
            EntityType = GetEffectEntityType(rule),
            EntityId = trigger.EntityId, // Default to same entity; can be overridden
            Payload = JsonDocument.Parse(JsonSerializer.Serialize(payload)),
            DelayTicks = rule.DelayTicks,
            CausalEventId = trigger.Id,
            CausalChainId = chainId,
            ChainDepth = currentDepth + 1
        };
    }

    private static string GetEffectEntityType(CausalityRule rule)
    {
        // Map domain layers to typical entity types
        return rule.EffectDomainLayer switch
        {
            "Geology" => "Region",
            "Climate" => "Region",
            "Hydrology" => "Region",
            "Species" => "Species",
            "Culture" => "Culture",
            "Settlement" => "Settlement",
            "Political" => "State",
            "Language" => "Language",
            _ => "Entity"
        };
    }

    /// <summary>
    /// Validates that the layer ordering follows RFC-010 §3.2 rules.
    /// Events can only flow from higher (lower number) to lower (higher number) layers.
    /// </summary>
    private static bool IsValidLayerOrdering(string triggerLayer, string effectLayer)
    {
        var layerOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["World"] = 0,
            ["Spatial"] = 1,
            ["Geology"] = 2,
            ["Climate"] = 3,
            ["Hydrology"] = 4,
            ["Species"] = 5,
            ["Culture"] = 6,
            ["Settlement"] = 7,
            ["Political"] = 8,
            ["Language"] = 9
        };

        if (!layerOrder.TryGetValue(triggerLayer, out var triggerIndex))
        {
            return true; // Unknown layers are allowed
        }

        if (!layerOrder.TryGetValue(effectLayer, out var effectIndex))
        {
            return true; // Unknown layers are allowed
        }

        // Effect layer must be same or lower (higher index) than trigger layer
        return effectIndex >= triggerIndex;
    }

    private void RegisterBuiltInRules()
    {
        // RFC-010 §5.1: Geology → Climate
        AddRule(new CausalityRule
        {
            Id = "rule_uplift_rainshadow",
            Name = "Mountain uplift creates rain shadow",
            TriggerEventType = "PlateUplift",
            TriggerDomainLayer = "Geology",
            TriggerCondition = null, // Will be: elevation > 2000
            EffectEventType = "RainShadow",
            EffectDomainLayer = "Climate",
            Probability = 0.9f,
            DelayTicks = 100,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental,
            Description = "High mountain ranges block moisture-laden winds, creating arid regions on the leeward side."
        });

        AddRule(new CausalityRule
        {
            Id = "rule_eruption_cooling",
            Name = "Major volcanic eruption causes global cooling",
            TriggerEventType = "VolcanicEruption",
            TriggerDomainLayer = "Geology",
            TriggerCondition = null, // Will be: VEI >= 6
            EffectEventType = "GlobalCooling",
            EffectDomainLayer = "Climate",
            Probability = 0.95f,
            DelayTicks = 10,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Catastrophic,
            Description = "Large volcanic eruptions inject sulfate aerosols into the stratosphere, reflecting sunlight."
        });

        // RFC-010 §5.2: Climate → Species
        AddRule(new CausalityRule
        {
            Id = "rule_iceage_bottleneck",
            Name = "Ice age causes species bottleneck",
            TriggerEventType = "IceAgeStart",
            TriggerDomainLayer = "Climate",
            TriggerCondition = null,
            EffectEventType = "Bottleneck",
            EffectDomainLayer = "Species",
            Probability = 0.6f,
            DelayTicks = 500,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental,
            Description = "Rapid climate change reduces habitat, causing population crashes in affected species."
        });

        AddRule(new CausalityRule
        {
            Id = "rule_desert_extinction",
            Name = "Desertification causes species extinction",
            TriggerEventType = "Desertification",
            TriggerDomainLayer = "Climate",
            TriggerCondition = null,
            EffectEventType = "Extinction",
            EffectDomainLayer = "Species",
            Probability = 0.4f,
            DelayTicks = 200,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental,
            Description = "Loss of water sources and vegetation leads to extinction of water-dependent species."
        });

        // RFC-010 §5.3: Climate → Culture
        AddRule(new CausalityRule
        {
            Id = "rule_drought_migration",
            Name = "Drought causes migration",
            TriggerEventType = "Desertification",
            TriggerDomainLayer = "Climate",
            TriggerCondition = null, // Will be: population > 500
            EffectEventType = "MigrationStart",
            EffectDomainLayer = "Culture",
            Probability = 0.8f,
            DelayTicks = 100,
            MaxPropagationDepth = 5,
            Category = CausalityCategory.Environmental,
            Description = "Water and food scarcity forces populations to migrate to more hospitable regions."
        });

        AddRule(new CausalityRule
        {
            Id = "rule_flood_settlement_destroyed",
            Name = "Mega-flood destroys settlement",
            TriggerEventType = "MegaFlood",
            TriggerDomainLayer = "Hydrology",
            TriggerCondition = "PayloadHelpers.GetDouble(input.Payload, \"peakDischarge\", 0.0) >= 1_000_000.0",
            EffectEventType = "SettlementDestroyed",
            EffectDomainLayer = "Settlement",
            Probability = 0.95f,
            DelayTicks = 1,
            MaxPropagationDepth = 3,
            Category = CausalityCategory.Catastrophic,
            Description = "Catastrophic flooding destroys settlements in flood zones."
        });

        // RFC-010 §5.5: Culture → Political
        AddRule(new CausalityRule
        {
            Id = "rule_culture_split_crisis",
            Name = "Culture split causes succession crisis",
            TriggerEventType = "CultureSplit",
            TriggerDomainLayer = "Culture",
            TriggerCondition = null,
            EffectEventType = "SuccessionCrisis",
            EffectDomainLayer = "Political",
            Probability = 0.5f,
            DelayTicks = 50,
            MaxPropagationDepth = 4,
            Category = CausalityCategory.Social,
            Description = "Cultural divisions weaken political unity, leading to disputed succession."
        });

        AddRule(new CausalityRule
        {
            Id = "rule_migration_border_dispute",
            Name = "Migration ends in border dispute",
            TriggerEventType = "MigrationEnd",
            TriggerDomainLayer = "Culture",
            TriggerCondition = null,
            EffectEventType = "BorderDispute",
            EffectDomainLayer = "Political",
            Probability = 0.7f,
            DelayTicks = 20,
            MaxPropagationDepth = 4,
            Category = CausalityCategory.Social,
            Description = "Migrating populations entering occupied territory causes territorial conflicts."
        });

        // RFC-010 §5.6: Political → Language
        AddRule(new CausalityRule
        {
            Id = "rule_state_script_standardization",
            Name = "State formation leads to script standardization",
            TriggerEventType = "StateFormed",
            TriggerDomainLayer = "Political",
            TriggerCondition = null,
            EffectEventType = "ScriptReform",
            EffectDomainLayer = "Language",
            Probability = 0.4f,
            DelayTicks = 200,
            MaxPropagationDepth = 3,
            Category = CausalityCategory.Social,
            Description = "Centralized states promote standardized writing systems for administration."
        });

        AddRule(new CausalityRule
        {
            Id = "rule_conquest_language_shift",
            Name = "Conquest causes language shift",
            TriggerEventType = "Conquest",
            TriggerDomainLayer = "Political",
            TriggerCondition = null,
            EffectEventType = "LanguageShift",
            EffectDomainLayer = "Language",
            Probability = 0.3f,
            DelayTicks = 500,
            MaxPropagationDepth = 3,
            Category = CausalityCategory.Social,
            Description = "Conquered populations gradually adopt the conqueror's prestigious language."
        });

        AddRule(new CausalityRule
        {
            Id = "rule_treaty_borrowing",
            Name = "Trade treaty leads to lexical borrowing",
            TriggerEventType = "TreatySigned",
            TriggerDomainLayer = "Political",
            TriggerCondition = null,
            EffectEventType = "Borrowing",
            EffectDomainLayer = "Language",
            Probability = 0.5f,
            DelayTicks = 100,
            MaxPropagationDepth = 3,
            Category = CausalityCategory.Social,
            Description = "Trade relationships introduce foreign vocabulary for goods and concepts."
        });
    }
}
