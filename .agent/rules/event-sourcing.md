# Event Sourcing Rules (CRITICAL)

**All agents working on sim-world MUST follow these rules.**

## Overview

Sim-world uses **event sourcing with hash chains** to create traceable, verifiable world history. Every significant change to the world is recorded as an immutable `WorldEvent`.

## Quick Reference

### Golden Rules

1. **EVENT-FIRST DESIGN** - Every world change creates an event
2. **IMMUTABLE EVENTS** - Never modify events, only append new ones
3. **HASH-CHAIN INTEGRITY** - Always verify previous hash when appending
4. **SIGNIFICANCE POLICY** - Not every micro-change gets an event (see below)
5. **CANONICAL JSON** - Use deterministic JSON serialization for hashing

---

## Core Concepts

### 1. What Gets an Event?

**✅ Log These Events:**

| Domain    | Event Examples                             | Why                        |
| --------- | ------------------------------------------ | -------------------------- |
| Species   | Speciation, major mutation                 | Evolutionary milestones    |
| Language  | Sound shift, semantic drift, script reform | Linguistic evolution       |
| Culture   | Settlement founding, cultural split        | Social changes             |
| Geology   | Plate collision, major erosion event       | Geological transformations |
| Climate   | Ice age start/end, significant warming     | Climate shifts             |
| Political | State formation, war, treaty               | Historical events          |
| History   | Epoch transitions, major discoveries       | Timeline markers           |

**❌ Don't Log These:**

| What                     | Why Not           | Alternative                                     |
| ------------------------ | ----------------- | ----------------------------------------------- |
| Every erosion tick       | Too granular      | Log periodic summaries (e.g., every 1000 ticks) |
| Temperature calculations | Derived data      | Recompute from climate events                   |
| Every population count   | Continuous change | Log only significant changes (>10% shift)       |
| UI state changes         | Not world state   | Client-side only                                |

### 2. The Historian Principle

**Ask: "Would a historian record this?"**

- A new species appearing: **YES** ✅
- A single creature dying: **NO** ❌
- A mountain forming: **YES** ✅
- A single grain of sand moving: **NO** ❌
- A language splitting: **YES** ✅
- A single phoneme shift: **MAYBE** (depends on significance)

---

## WorldEvent Schema

### Core Structure

```csharp
public sealed record WorldEvent
{
    // Identity
    public required string Id { get; init; }              // Unique event ID (GUID)
    public required string WorldId { get; init; }         // Which world this belongs to

    // Versioning
    public required int SchemaVersion { get; init; }      // Event schema version (for migrations)

    // Timing
    public required long Tick { get; init; }              // Canonical simulation tick
    public required DateTimeOffset RecordedAt { get; init; } // Real-world timestamp

    // Classification
    public required string EventType { get; init; }       // "SoundShift", "Speciation", etc.
    public required string DomainLayer { get; init; }     // "Species", "Language", "Culture", etc.

    // Target Entity
    public required string EntityType { get; init; }      // "Language", "Species", "Region"
    public required string EntityId { get; init; }        // ArangoDB document key

    // Payload
    public required JsonDocument Payload { get; init; }   // Event-specific data

    // Hash Chain
    public required string? PreviousHash { get; init; }   // Previous event hash (null for genesis)
    public required string Hash { get; init; }            // SHA256 of canonical form

    // Causality
    public string? CausalEventId { get; init; }           // Immediate triggering event
    public string? CausalChainId { get; init; }           // Causal chain grouping

    // Metadata
    public string? Description { get; init; }             // Human-readable summary
    public int? SignificanceScore { get; init; }          // 1-10 importance
}
```

**See**: [RFC-002](../../docs/rfcs/002-event-sourcing-hash-chain.md) for complete specification.

### Domain Layers

Valid values for `DomainLayer`:

- `World` - World-level events (genesis, epoch transitions)
- `Spatial` - Spatial/regional events
- `Geology` - Tectonics, erosion, deposition
- `Climate` - Temperature, precipitation, wind patterns
- `Hydrology` - Oceans, rivers, lakes
- `Species` - Evolution, speciation, extinction
- `Language` - Sound changes, semantic shifts, script reforms
- `Culture` - Cultural traits, settlements, trade
- `Political` - States, borders, diplomacy, wars
- `History` - Meta-events, discoveries, epoch markers

### Event Types (Examples)

See [RFC-001 Appendix B](../../docs/rfcs/001-sim-world-architecture.md) for authoritative list.

**Common Event Types:**

```
Genesis              - World creation
EpochStart          - New epoch begins
EpochEnd            - Epoch ends

Speciation          - New species emerges
Mutation            - Genetic change
Extinction          - Species dies out

SoundShift          - Sound change rule applied
SemanticDrift       - Meaning change
ScriptReform        - Writing system change

PlateUplift         - Tectonic uplift
Erosion             - Major erosion event
Deposition          - Sediment deposition

SettlementFounded   - New settlement
CultureSplit        - Culture divides
StateFormed         - Political entity created
```

---

## Hash Chain Implementation

### Canonical Hash Computation

**CRITICAL**: Use deterministic JSON serialization with sorted keys.

```csharp
public static string ComputeHash(WorldEvent evt, string? previousHash)
{
    // Create canonical representation with sorted keys
    var canonical = new Dictionary<string, object>
    {
        ["schemaVersion"] = evt.SchemaVersion,
        ["tick"] = evt.Tick,
        ["eventType"] = evt.EventType,
        ["domainLayer"] = evt.DomainLayer,
        ["entityType"] = evt.EntityType,
        ["entityId"] = evt.EntityId,
        ["payload"] = CanonicalJson.Serialize(evt.Payload),
        ["previousHash"] = previousHash ?? ""
    };

    var canonicalJson = CanonicalJson.Serialize(canonical);
    var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson));
    return Convert.ToHexString(hash).ToLowerInvariant();
}
```

**Canonical JSON Rules:**

1. **Sorted keys** - Always serialize object keys in alphabetical order
2. **No whitespace** - Compact JSON (no pretty-printing)
3. **UTF-8 encoding** - Consistent encoding for hashing
4. **Deterministic numbers** - No floating-point precision issues

### Hash Chain Verification

```csharp
public static async Task<bool> VerifyHashChain(
    IEnumerable<WorldEvent> events)
{
    string? previousHash = null;

    foreach (var evt in events.OrderBy(e => e.Tick))
    {
        var expectedHash = ComputeHash(evt, previousHash);

        if (evt.Hash != expectedHash)
        {
            _logger.LogError(
                "Hash mismatch at tick {Tick}: expected {Expected}, got {Actual}",
                evt.Tick, expectedHash, evt.Hash);
            return false;
        }

        previousHash = evt.Hash;
    }

    return true;
}
```

**When to Verify:**

- ✅ After bulk imports from JSON
- ✅ Before critical operations (epoch transitions)
- ✅ During world load (startup)
- ✅ After database migrations
- ❌ Not on every single event append (too slow)

---

## Causality Tracking

### CausalEventId

**Purpose**: Link immediate cause-and-effect.

```csharp
// Drought event causes migration
var droughtEvent = new WorldEvent
{
    EventType = "Drought",
    CausalEventId = null  // Root cause
};

var migrationEvent = new WorldEvent
{
    EventType = "Migration",
    CausalEventId = droughtEvent.Id  // Caused by drought
};
```

### CausalChainId

**Purpose**: Group related events into causal cascades.

```csharp
var chainId = $"chain_drought_cascade_{Guid.NewGuid()}";

// All events in the cascade share the same chain ID
var droughtEvent = new WorldEvent
{
    EventType = "Drought",
    CausalChainId = chainId,
    CausalEventId = null
};

var migrationEvent = new WorldEvent
{
    EventType = "Migration",
    CausalChainId = chainId,
    CausalEventId = droughtEvent.Id
};

var cultureSplitEvent = new WorldEvent
{
    EventType = "CultureSplit",
    CausalChainId = chainId,
    CausalEventId = migrationEvent.Id
};
```

**UI Usage**: Show "ripple effects" by querying all events with same `CausalChainId`.

---

## Event Emission Patterns

### Basic Emission

```csharp
public async Task<WorldEvent> EmitEvent(
    string worldId,
    string eventType,
    string domainLayer,
    string entityType,
    string entityId,
    object payload,
    long tick,
    string? causalEventId = null,
    string? causalChainId = null)
{
    // Get previous event hash
    var previousEvent = await _repository.GetLastEventAsync(worldId);
    var previousHash = previousEvent?.Hash;

    // Create event
    var evt = new WorldEvent
    {
        Id = Guid.NewGuid().ToString(),
        WorldId = worldId,
        SchemaVersion = 1,
        Tick = tick,
        RecordedAt = DateTimeOffset.UtcNow,
        EventType = eventType,
        DomainLayer = domainLayer,
        EntityType = entityType,
        EntityId = entityId,
        Payload = JsonDocument.Parse(JsonSerializer.Serialize(payload)),
        PreviousHash = previousHash,
        CausalEventId = causalEventId,
        CausalChainId = causalChainId
    };

    // Compute hash
    evt = evt with { Hash = ComputeHash(evt, previousHash) };

    // Persist
    await _repository.AppendEventAsync(evt);

    return evt;
}
```

### Batched Emission

For multiple related events at same tick:

```csharp
public async Task<IReadOnlyList<WorldEvent>> EmitEventBatch(
    string worldId,
    IEnumerable<EventSpec> specs,
    long tick)
{
    var events = new List<WorldEvent>();
    var previousHash = (await _repository.GetLastEventAsync(worldId))?.Hash;

    foreach (var spec in specs)
    {
        var evt = CreateEvent(worldId, spec, tick, previousHash);
        events.Add(evt);
        previousHash = evt.Hash;
    }

    await _repository.AppendEventBatchAsync(events);
    return events;
}
```

---

## Significance Policy

### Scoring Guidelines

**SignificanceScore (1-10):**

| Score | Meaning               | Examples                                     |
| ----- | --------------------- | -------------------------------------------- |
| 10    | World-shaking         | Genesis, mass extinction, ice age            |
| 8-9   | Civilization-defining | State formation, major war, script invention |
| 6-7   | Regionally important  | Settlement founding, cultural split          |
| 4-5   | Locally significant   | Species speciation, sound shift              |
| 2-3   | Notable but minor     | Small mutation, semantic drift               |
| 1     | Barely significant    | Edge cases, debugging events                 |

### Filtering Policy

```csharp
public bool ShouldEmitEvent(string eventType, int significanceScore)
{
    // Configuration-driven thresholds
    var threshold = _config.GetSignificanceThreshold(eventType);
    return significanceScore >= threshold;
}
```

**Example Configuration:**

```json
{
  "significanceThresholds": {
    "Speciation": 5,
    "Mutation": 3,
    "SoundShift": 4,
    "SemanticDrift": 3,
    "Erosion": 6,
    "PlateUplift": 7,
    "SettlementFounded": 6
  }
}
```

---

## Common Patterns

### Pattern: Periodic Summary Events

For continuous processes (erosion, population growth):

```csharp
// Instead of event per tick, emit summary every N ticks
if (currentTick % 1000 == 0)
{
    await EmitEvent(
        worldId,
        "ErosionSummary",
        "Geology",
        "Region",
        regionId,
        new {
            ticksElapsed = 1000,
            totalErosion = accumulatedErosion,
            peakErosionRate = maxRate
        },
        currentTick
    );

    // Reset accumulator
    accumulatedErosion = 0;
}
```

### Pattern: Threshold-Based Events

For gradual changes:

```csharp
// Emit event only when change exceeds threshold
var fitnessChange = Math.Abs(newFitness - oldFitness);
if (fitnessChange > 0.1)  // 10% change threshold
{
    await EmitEvent(
        worldId,
        "FitnessChange",
        "Species",
        "Species",
        speciesId,
        new { oldFitness, newFitness, delta = fitnessChange },
        currentTick
    );
}
```

### Pattern: Causal Cascade

```csharp
// Start a causal chain
var chainId = $"chain_{eventType}_{Guid.NewGuid()}";

var rootEvent = await EmitEvent(
    worldId, "Drought", "Climate", "Region", regionId,
    droughtData, tick,
    causalChainId: chainId
);

// Follow-on events reference the chain
var migrationEvent = await EmitEvent(
    worldId, "Migration", "Culture", "Culture", cultureId,
    migrationData, tick + 100,
    causalEventId: rootEvent.Id,
    causalChainId: chainId
);

var splitEvent = await EmitEvent(
    worldId, "CultureSplit", "Culture", "Culture", cultureId,
    splitData, tick + 200,
    causalEventId: migrationEvent.Id,
    causalChainId: chainId
);
```

---

## Integration with Other Systems

### With Schema Management

Events are defined in JSON Schema:

```bash
# 1. Define event payload schema
code schemas/sound-shift-event.schema.json

# 2. Generate DTOs
task generate-dtos

# 3. Use generated DTOs in event emission
var payload = new SoundShiftEventDto { ... };
await EmitEvent(..., payload, ...);
```

### With Graph Storage

Events create or modify graph entities:

```csharp
// Event creates a new language node
await EmitEvent(
    worldId, "LanguageSplit", "Language", "Language", newLanguageId,
    languageData, tick
);

// Also create graph edge
await _graphDb.CreateEdge(
    "evolves_from",
    from: newLanguageId,
    to: parentLanguageId,
    properties: new { splitEvent = eventId }
);
```

### With State Materialization

Events are replayed to build current state:

```csharp
public async Task<WorldState> MaterializeState(string worldId, long? upToTick = null)
{
    var events = await _repository.GetEventsAsync(worldId, upToTick);
    var state = new WorldState();

    foreach (var evt in events.OrderBy(e => e.Tick))
    {
        await _eventHandlers[evt.EventType].Apply(state, evt);
    }

    return state;
}
```

---

## Resources

- **[RFC-002](../../docs/rfcs/002-event-sourcing-hash-chain.md)** - Complete event sourcing specification
- **[RFC-001](../../docs/rfcs/001-sim-world-architecture.md)** - Overall architecture
- **[schema-events.instructions.md](../../../../.github/instructions/schema-events.instructions.md)** - Schema-first patterns
- **[world-event.schema.json](../../project/schemas/world-event.schema.json)** - Event schema definition
