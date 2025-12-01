# RFC-010: Cross-Layer Causality & Inference Rules

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Depends On: RFC-001, RFC-002

---

## 1. Overview

Sim-World simulates interconnected systems: geology affects climate, climate affects species, species affect cultures. This RFC defines:

1. **Causality Tracking** - How events link across domain layers
2. **Inference Rules** - When one event triggers another
3. **Propagation Control** - Preventing infinite cascades
4. **Rule Engine Integration** - Microsoft.RulesEngine for policy-driven causality

The goal is to create a **traceable causal graph** where any world state can be explained by following the chain of causes.

---

## 2. Core Concepts

### 2.1 Causal Relationships

Events can trigger other events across layers:

```
Geology Layer                Climate Layer               Species Layer
┌─────────────────┐         ┌─────────────────┐         ┌─────────────────┐
│ PlateUplift     │────────►│ RainShadow      │────────►│ SpeciesDecline  │
│ (mountain forms)│         │ (desert forms)  │         │ (habitat loss)  │
└─────────────────┘         └─────────────────┘         └─────────────────┘
                                    │
                                    ▼
                            ┌─────────────────┐
                            │ CultureMigration│
                            │ (flee drought)  │
                            └─────────────────┘
```

### 2.2 Causality Fields in WorldEvent

From RFC-002, events have:

```csharp
public sealed record WorldEvent
{
    // ... other fields ...

    /// <summary>
    /// The single event that directly triggered this event.
    /// Null for root-cause events (external triggers, scheduled events).
    /// </summary>
    public string? CausalEventId { get; init; }

    /// <summary>
    /// Groups events into causal chains for UI visualization.
    /// All events in a cascade share the same chain ID.
    /// </summary>
    public string? CausalChainId { get; init; }
}
```

### 2.3 Causal Chain Lifecycle

```
1. ROOT EVENT (no cause)
   └─► CausalEventId = null
   └─► CausalChainId = new GUID (starts chain)

2. TRIGGERED EVENTS
   └─► CausalEventId = triggering event's ID
   └─► CausalChainId = same as trigger's chain

3. CHAIN END
   └─► When no more events are triggered
   └─► Chain is complete and queryable
```

---

## 3. Layer Dependency Graph

### 3.1 Canonical Layer Order

Events flow downward; upper layers cannot cause events in lower layers:

```
Level 0: WORLD (Genesis, Cataclysm, PhaseTransition)
    │
    ▼
Level 1: GEOLOGY (PlateUplift, Erosion, Volcanism)
    │
    ▼
Level 2: CLIMATE (IceAge, Desertification, MonsoonShift)
    │
    ├──────────────────────────────────┐
    ▼                                  ▼
Level 3: HYDROLOGY                  SPECIES
         (RiverChange, Flood)       (Speciation, Extinction)
    │                                  │
    └──────────────┬───────────────────┘
                   ▼
Level 4: CULTURE (CultureSplit, Migration, Settlement)
                   │
                   ▼
Level 5: POLITICAL (StateFormed, War, Treaty)
                   │
                   ▼
Level 6: LANGUAGE (SoundShift, ScriptReform)
```

### 3.2 Allowed Causality Directions

| From Layer | Can Cause Events In                                     |
| ---------- | ------------------------------------------------------- |
| World      | Geology, Climate, Species, Culture, Political, Language |
| Geology    | Climate, Hydrology, Species, Culture                    |
| Climate    | Hydrology, Species, Culture                             |
| Hydrology  | Species, Culture, Settlement                            |
| Species    | Culture (domestication, hunting)                        |
| Culture    | Political, Language, Settlement                         |
| Political  | Culture, Language, Settlement                           |
| Language   | (terminal layer - no downstream)                        |

**Reverse causality is NOT allowed** (e.g., a war cannot cause a volcano).

---

## 4. Causality Rules

### 4.1 Rule Definition

```csharp
/// <summary>
/// A rule that determines when one event triggers another.
/// </summary>
public record CausalityRule
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    // Trigger conditions
    public required string TriggerEventType { get; init; }
    public required string TriggerDomainLayer { get; init; }
    public required string? TriggerCondition { get; init; }  // Expression (see §4.2)

    // Effect
    public required string EffectEventType { get; init; }
    public required string EffectDomainLayer { get; init; }

    // Control
    public required float Probability { get; init; }          // 0.0 to 1.0
    public required int DelayTicks { get; init; }             // Ticks before effect
    public required int MaxPropagationDepth { get; init; }    // Cascade limit

    // Metadata
    public required CausalityCategory Category { get; init; }
    public string? Description { get; init; }
}

public enum CausalityCategory
{
    Environmental,    // Geology → Climate, Climate → Species
    Ecological,       // Species → Species, Species → Culture
    Social,           // Culture → Political, Political → Language
    Catastrophic      // Cataclysm → Everything
}
```

### 4.2 Condition Expressions

Conditions use a simple expression language (or Microsoft.RulesEngine expressions):

```json
{
  "id": "rule_drought_migration",
  "name": "Drought causes migration",
  "triggerEventType": "Desertification",
  "triggerDomainLayer": "Climate",
  "triggerCondition": "payload.rainfallChange < -300 AND affectedRegion.population > 1000",
  "effectEventType": "MigrationStart",
  "effectDomainLayer": "Culture",
  "probability": 0.8,
  "delayTicks": 100,
  "maxPropagationDepth": 5
}
```

---

## 5. Built-in Causality Rules

### 5.1 Geology → Climate

| Trigger          | Effect            | Condition               | Probability |
| ---------------- | ----------------- | ----------------------- | ----------- |
| PlateUplift      | RainShadow        | elevation > 2000m       | 0.9         |
| VolcanicEruption | GlobalCooling     | VEI >= 6                | 0.95        |
| PlateUplift      | RiverCourseChange | affects major watershed | 0.7         |

### 5.2 Climate → Species

| Trigger          | Effect            | Condition                           | Probability |
| ---------------- | ----------------- | ----------------------------------- | ----------- |
| IceAgeStart      | SpeciesBottleneck | tropical species in affected region | 0.6         |
| Desertification  | SpeciesExtinction | small population, low mobility      | 0.4         |
| ClimateZoneShift | Speciation        | isolated population                 | 0.3         |

### 5.3 Climate → Culture

| Trigger         | Effect              | Condition                          | Probability |
| --------------- | ------------------- | ---------------------------------- | ----------- |
| Desertification | MigrationStart      | population > 500, rainfall < 200mm | 0.8         |
| IceAgeEnd       | PopulationGrowth    | new habitable land                 | 0.7         |
| MegaFlood       | SettlementDestroyed | settlement in flood zone           | 0.95        |

### 5.4 Species → Culture

| Trigger                   | Effect             | Condition                                 | Probability |
| ------------------------- | ------------------ | ----------------------------------------- | ----------- |
| SpeciesExtinction         | CultureTraitChange | hunted species, culture relies on hunting | 0.6         |
| Speciation (domesticable) | TechAdvance        | culture has agriculture trait             | 0.4         |

### 5.5 Culture → Political

| Trigger           | Effect           | Condition                         | Probability |
| ----------------- | ---------------- | --------------------------------- | ----------- |
| CultureSplit      | SuccessionCrisis | split affects ruling dynasty      | 0.5         |
| MigrationEnd      | BorderDispute    | migrants enter occupied territory | 0.7         |
| SettlementFounded | TerritorialClaim | near existing state               | 0.6         |

### 5.6 Political → Language

| Trigger      | Effect                | Condition                           | Probability |
| ------------ | --------------------- | ----------------------------------- | ----------- |
| StateFormed  | ScriptStandardization | multi-culture state                 | 0.4         |
| Conquest     | LanguageShift         | conqueror language prestige > local | 0.3         |
| TreatySigned | LexicalBorrowing      | trade treaty                        | 0.5         |

---

## 6. Causality Engine

### 6.1 Engine Interface

```csharp
public interface ICausalityEngine
{
    /// <summary>
    /// Evaluate an event and return any triggered events.
    /// </summary>
    Task<IReadOnlyList<TriggeredEvent>> EvaluateAsync(
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct = default);

    /// <summary>
    /// Get all rules that could trigger from an event type.
    /// </summary>
    IReadOnlyList<CausalityRule> GetRulesForEventType(string eventType);

    /// <summary>
    /// Add a custom causality rule.
    /// </summary>
    void AddRule(CausalityRule rule);
}

public record TriggeredEvent
{
    public required CausalityRule Rule { get; init; }
    public required string EventType { get; init; }
    public required string DomainLayer { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public required JsonDocument Payload { get; init; }
    public required int DelayTicks { get; init; }
    public required string CausalEventId { get; init; }
    public required string CausalChainId { get; init; }
}
```

### 6.2 Engine Implementation

```csharp
public class CausalityEngine : ICausalityEngine
{
    private readonly Dictionary<string, List<CausalityRule>> _rulesByTrigger;
    private readonly RulesEngine _rulesEngine;  // Microsoft.RulesEngine
    private readonly Random _random;

    public async Task<IReadOnlyList<TriggeredEvent>> EvaluateAsync(
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct)
    {
        var triggered = new List<TriggeredEvent>();

        if (!_rulesByTrigger.TryGetValue(trigger.EventType, out var rules))
            return triggered;

        // Check propagation depth
        var depth = await GetChainDepthAsync(trigger.CausalChainId, ct);

        foreach (var rule in rules)
        {
            // Depth limit check
            if (depth >= rule.MaxPropagationDepth)
                continue;

            // Probability check
            if (_random.NextDouble() > rule.Probability)
                continue;

            // Condition check (via RulesEngine)
            if (!await EvaluateConditionAsync(rule, trigger, worldState, ct))
                continue;

            // Generate triggered event
            var effect = await GenerateEffectEventAsync(rule, trigger, worldState, ct);
            if (effect != null)
                triggered.Add(effect);
        }

        return triggered;
    }

    private async Task<bool> EvaluateConditionAsync(
        CausalityRule rule,
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(rule.TriggerCondition))
            return true;

        // Build context for RulesEngine
        var context = new
        {
            payload = trigger.Payload,
            entityId = trigger.EntityId,
            tick = trigger.Tick,
            affectedRegion = await GetAffectedRegionAsync(trigger, worldState, ct)
        };

        var result = await _rulesEngine.ExecuteAllRulesAsync(
            rule.Id,
            new RuleParameter("input", context));

        return result.FirstOrDefault()?.IsSuccess ?? false;
    }
}
```

---

## 7. Propagation Control

### 7.1 Preventing Infinite Cascades

```csharp
public class PropagationController
{
    public const int GlobalMaxDepth = 10;
    public const int MaxEventsPerChain = 1000;
    public static readonly TimeSpan MaxChainDuration = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<string, ChainState> _activeChains = new();

    public bool ShouldContinue(string chainId, int currentDepth)
    {
        if (currentDepth >= GlobalMaxDepth)
        {
            LogWarning($"Chain {chainId} hit depth limit");
            return false;
        }

        if (!_activeChains.TryGetValue(chainId, out var state))
            return true;

        if (state.EventCount >= MaxEventsPerChain)
        {
            LogWarning($"Chain {chainId} hit event count limit");
            return false;
        }

        if (DateTime.UtcNow - state.StartTime > MaxChainDuration)
        {
            LogWarning($"Chain {chainId} hit duration limit");
            return false;
        }

        return true;
    }
}
```

### 7.2 Cycle Detection

```csharp
public class CycleDetector
{
    /// <summary>
    /// Check if adding this effect would create a causality cycle.
    /// </summary>
    public bool WouldCreateCycle(
        WorldEvent trigger,
        TriggeredEvent effect,
        IReadOnlyList<WorldEvent> chainHistory)
    {
        // Check if we're about to affect an entity that caused an earlier event
        var triggerEntitySet = chainHistory
            .Select(e => (e.EntityType, e.EntityId))
            .ToHashSet();

        var effectEntity = (effect.EntityType, effect.EntityId);

        // If the effect targets an entity that already triggered something in this chain,
        // we might be creating a cycle
        return triggerEntitySet.Contains(effectEntity);
    }
}
```

---

## 8. Rule Engine Integration

### 8.1 Microsoft.RulesEngine Setup

```csharp
public class CausalityRulesEngineSetup
{
    public RulesEngine BuildEngine(IEnumerable<CausalityRule> rules)
    {
        var workflows = rules
            .GroupBy(r => r.Category)
            .Select(g => new Workflow
            {
                WorkflowName = g.Key.ToString(),
                Rules = g.Select(BuildRule).ToList()
            })
            .ToArray();

        return new RulesEngine(workflows, new ReSettings
        {
            CustomTypes = new[] { typeof(PayloadHelpers) }
        });
    }

    private Rule BuildRule(CausalityRule rule)
    {
        return new Rule
        {
            RuleName = rule.Id,
            SuccessEvent = rule.EffectEventType,
            Expression = rule.TriggerCondition ?? "true",
            Actions = new RuleActions
            {
                OnSuccess = new ActionInfo
                {
                    Name = "TriggerEvent",
                    Context = new Dictionary<string, object>
                    {
                        ["effectType"] = rule.EffectEventType,
                        ["effectLayer"] = rule.EffectDomainLayer,
                        ["delayTicks"] = rule.DelayTicks
                    }
                }
            }
        };
    }
}
```

### 8.2 Rule Configuration (JSON)

```json
{
  "CausalityWorkflows": [
    {
      "Category": "Environmental",
      "Rules": [
        {
          "Id": "rule_uplift_rainshadow",
          "Name": "Mountain formation creates rain shadow",
          "TriggerEventType": "PlateUplift",
          "TriggerDomainLayer": "Geology",
          "TriggerCondition": "input.payload.upliftAmount > 2000",
          "EffectEventType": "RainShadowFormation",
          "EffectDomainLayer": "Climate",
          "Probability": 0.9,
          "DelayTicks": 1000,
          "MaxPropagationDepth": 5
        },
        {
          "Id": "rule_volcano_cooling",
          "Name": "Major eruption causes global cooling",
          "TriggerEventType": "VolcanicEruption",
          "TriggerDomainLayer": "Geology",
          "TriggerCondition": "input.payload.magnitude >= 6",
          "EffectEventType": "GlobalCooling",
          "EffectDomainLayer": "Climate",
          "Probability": 0.95,
          "DelayTicks": 10,
          "MaxPropagationDepth": 3
        }
      ]
    }
  ]
}
```

---

## 9. Querying Causal Chains

### 9.1 Get Chain for Event

```aql
// Get full causal chain for an event
LET startEvent = DOCUMENT("events", @eventId)
LET chainId = startEvent.causalChainId

FOR evt IN events
  FILTER evt.causalChainId == chainId
  SORT evt.tick ASC
  RETURN {
    id: evt._key,
    type: evt.eventType,
    layer: evt.domainLayer,
    tick: evt.tick,
    causedBy: evt.causalEventId
  }
```

### 9.2 Get Downstream Effects

```aql
// Find all events caused by a specific event
FOR evt IN events
  FILTER evt.causalEventId == @eventId
  RETURN evt
```

### 9.3 Get Root Cause

```aql
// Trace back to root cause
LET targetEvent = DOCUMENT("events", @eventId)

LET rootCause = (
  FOR evt IN events
    FILTER evt.causalChainId == targetEvent.causalChainId
    FILTER evt.causalEventId == null
    RETURN evt
)[0]

RETURN {
  target: targetEvent,
  rootCause: rootCause,
  chainLength: LENGTH(
    FOR e IN events
      FILTER e.causalChainId == targetEvent.causalChainId
      RETURN 1
  )
}
```

---

## 10. Visualization

### 10.1 Causal Graph UI

```
Event: "Great Drought of Year 10500"
├── Root Cause: PlateUplift (tick 10200)
│   └── "Coastal Mountains formed, blocking moisture"
│
├── Intermediate: RainShadowFormation (tick 10250)
│   └── "Rainfall dropped by 400mm/year"
│
├── Intermediate: Desertification (tick 10400)
│   └── "Grassland → Desert transition"
│
├── This Event: MigrationStart (tick 10500)
│   └── "River People flee to coastal regions"
│
└── Downstream Effects:
    ├── BorderDispute (tick 10550)
    ├── CultureSplit (tick 10600)
    └── LanguageDivergence (tick 10800)
```

### 10.2 UI Query

```csharp
public record CausalChainVisualization
{
    public required WorldEvent RootCause { get; init; }
    public required List<CausalStep> Steps { get; init; }
    public required int TotalEvents { get; init; }
    public required long TickSpan { get; init; }
}

public record CausalStep
{
    public required WorldEvent Event { get; init; }
    public required int Depth { get; init; }
    public required string? CausedByEventType { get; init; }
    public required List<string> DownstreamEventTypes { get; init; }
}
```

---

## 11. Event Ingestion Pipeline

This section clarifies **when** the causality engine runs in the overall event flow:

```
┌───────────────────────────────────────────────────────────────────────────────┐
│                         EVENT INGESTION PIPELINE                          │
└───────────────────────────────────────────────────────────────────────────────┘

1. RAW CAUSE (simulation engine, user action, scheduled tick)
        │
        ▼
2. CREATE WorldEvent
   • Assign Id, Tick, EventType, EntityId
   • Compute Hash = SHA256(previousHash + payload)
   • Set CausalEventId if triggered by another event
        │
        ▼
3. APPEND to EventStore
   • Event is now immutable and part of hash chain
   • Returns confirmed event with final hash
        │
        ▼
4. CAUSALITY ENGINE EVALUATION  ◄─── THIS RFC
   • Load rules matching this EventType
   • Evaluate conditions against current world state
   • Apply probability and propagation limits
   • Generate TriggeredEvents (if any)
        │
        ├─────────────────────────────────┐
        ▼                                 ▼
5a. TRIGGERED EVENTS                5b. NO TRIGGERS
    • For each TriggeredEvent:          • Continue to step 6
      - Apply delay (queue if needed)
      - Recursively enter step 2
      - Respect depth limits
        │
        ▼
6. PROJECTORS (RFC-009)
   • Execute in layer order (World → Spatial → ... → Language)
   • Update materialized views
   • Update projection checkpoints
        │
        ▼
7. SNAPSHOT CHECK
   • Evaluate SnapshotPolicy
   • Create snapshot if threshold met
        │
        ▼
8. DONE - Event fully processed
```

### 11.1 Key Invariants

1. **Events are immutable after step 3** - Hash chain integrity
2. **Causality runs BEFORE projection** - Triggered events are also projected
3. **Projection order follows layer dependency** - Per RFC-009 §6.3
4. **Delayed events are queued** - Not executed immediately if `DelayTicks > 0`

### 11.2 Implementation Sketch

```csharp
public class EventIngestionPipeline
{
    public async Task IngestAsync(WorldEvent evt, CancellationToken ct)
    {
        // Step 3: Append to store
        var confirmed = await _eventStore.AppendAsync(evt, ct);

        // Step 4: Causality evaluation
        var triggered = await _causalityEngine.EvaluateAsync(confirmed, _worldState, ct);

        // Step 5a: Process triggered events (recursive)
        foreach (var trigger in triggered)
        {
            if (trigger.DelayTicks > 0)
            {
                await _delayQueue.EnqueueAsync(trigger, ct);
            }
            else
            {
                var childEvent = CreateEventFromTrigger(trigger, confirmed);
                await IngestAsync(childEvent, ct);  // Recursive
            }
        }

        // Step 6: Projection
        await _projectionService.ProjectEventAsync(confirmed, ct);

        // Step 7: Snapshot check
        if (_snapshotPolicy.ShouldSnapshot(confirmed, _snapshotContext))
        {
            await _snapshotService.CreateSnapshotAsync(evt.WorldId, evt.Tick, ct);
        }
    }
}
```

---

## 12. Summary

RFC-010 establishes:

1. **Causality Tracking** - `CausalEventId` and `CausalChainId` in events
2. **Layer Dependency** - Canonical order prevents reverse causality
3. **Rule Definition** - Declarative rules with conditions and probability
4. **Rule Engine** - Microsoft.RulesEngine for complex conditions
5. **Propagation Control** - Depth limits, cycle detection, timeouts
6. **Query Patterns** - Trace chains, find root causes, visualize

This enables the core Sim-World vision: **every world state is explainable by following its causal chain**.

---

## Appendix A: Related RFCs

| RFC     | Relationship                                  |
| ------- | --------------------------------------------- |
| RFC-001 | Event causality fields defined                |
| RFC-002 | Event schema with CausalEventId/CausalChainId |
| RFC-005 | Geology → Climate causality                   |
| RFC-006 | Culture → Political causality                 |
| RFC-007 | Climate → Species causality                   |
| RFC-009 | Projector ordering respects causality         |
