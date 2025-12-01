---
description: Guidelines for schema-first design with JSON Schema and event sourcing in Sim-World
applyTo: "**/*"
---

# Sim-World Schema & Event Guidelines

## Core Principles

### 1. Schema-First Design

- **ALWAYS** define JSON schemas before writing C# code
- Schemas live in `schemas/*.schema.json`
- DTOs are generated via QuickType - **NEVER hand-write DTOs**
- Domain models are separate from DTOs

### 2. Event Sourcing

- Every world change is a `WorldEvent`
- Events are append-only and hash-chained
- State is derived from replaying events
- Use snapshots for performance, not as primary storage

### 3. Graph-Native Thinking

- Relationships are first-class (ArangoDB edges)
- Query patterns: ancestry, lineage, etymology, causality
- Use AQL for graph traversals, not client-side joins

## Event Emission Rules

### When to Emit Events

| Scenario               | Emit Event? | Event Type                 |
| ---------------------- | ----------- | -------------------------- |
| Species mutation       | ✅ Yes      | `Speciation` or `Mutation` |
| Sound change applied   | ✅ Yes      | `SoundShift`               |
| Settlement founded     | ✅ Yes      | `SettlementFounded`        |
| Temperature calculated | ❌ No       | (Derived from simulation)  |
| Every erosion tick     | ❌ No       | (Too granular)             |
| Epoch transition       | ✅ Yes      | `EpochStart`/`EpochEnd`    |

### Event Granularity

- **Log what a historian would record**, not every micro-step
- For continuous processes (erosion), log summary events periodically
- For discrete events (speciation, war), log each one

## Hash Chain Integrity

### Computing Hashes

```csharp
// Canonical form for hashing
var canonical = new {
    tick = evt.Tick,
    eventType = evt.EventType,
    domainLayer = evt.DomainLayer,
    entityType = evt.EntityType,
    entityId = evt.EntityId,
    payload = evt.Payload.RootElement.ToString(),
    previousHash = previousHash ?? ""
};
var hash = SHA256(JsonSerialize(canonical));
```

### Verification

- Always verify chain integrity after bulk imports
- Log verification failures with context
- Never modify existing events - append corrections instead

## Domain Layer Boundaries

```
World
├── Geology (plates, terrain, bedrock)
├── Climate (temperature, precipitation, wind)
├── Hydrology (oceans, rivers, lakes)
├── Species (genomes, populations, evolution)
├── Language (lexemes, phonology, scripts)
├── Culture (traits, settlements, trade)
├── Political (states, borders, diplomacy)
└── History (events, dynasties, conflicts)
```

## Language System Layers

1. **Lexeme** - Abstract meaning (language-independent)
2. **OrthForm** - Latin-style surface form
3. **Glyph** - CJK-style symbolic character

**Rule**: Same lexeme can have multiple orthographic representations

## ArangoDB Collections

### Document Collections

- `worlds` - World root documents
- `events` - Hash-chained world events
- `species` - Species definitions
- `languages` - Language definitions
- `lexemes` - Abstract word meanings
- `orthforms` - Latin-style representations
- `glyphs` - CJK-style characters
- `cultures` - Cultural definitions
- `settlements` - Settlement data
- `states` - Political entities
- `regions` - Geographic regions

### Edge Collections

- `evolves_from` - Species/language ancestry
- `derived_from` - Lexeme etymology
- `written_as` - Lexeme → OrthForm/Glyph
- `triggered_by` - Event causality
- `belongs_to` - Entity membership
- `borders` - Region/state adjacency
- `trade_route` - Settlement connections

## Common Patterns

### Emitting an Event

```csharp
await _events.AppendAsync(
    worldId: world.Id,
    eventType: "SoundShift",
    domainLayer: "Language",
    entityType: "Language",
    entityId: language.Id,
    payload: JsonDocument.Parse(JsonSerializer.Serialize(new {
        ruleId = rule.Id,
        pattern = rule.Notation,
        affectedLexemes = affected.Select(l => l.Id)
    })),
    tick: currentTick,
    causalEventId: triggeringEventId
);
```

### Querying Ancestry

```aql
FOR ancestor IN 1..10 OUTBOUND @startNode evolves_from
    RETURN ancestor
```

### Querying Etymology

```aql
FOR v, e, p IN 1..20 OUTBOUND @lexeme derived_from
    RETURN { form: v.protoForm, rule: e.soundChangeApplied }
```
