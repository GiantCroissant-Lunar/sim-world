# RFC-006 Implementation Analysis: Phase 1 - Preparation & Alignment

## Executive Summary

This analysis documents the findings from Phase 1 of RFC-006 (Traceable Culture & Politics) implementation. The goal was to understand the existing codebase structure, review relevant documentation, and align with existing patterns to prepare for culture and politics layer integration.

## 1. Core Architecture Understanding

### 1.1 Event Sourcing System

**Key Components:**

- **WorldEvent**: Immutable record with hash-chaining for integrity
- **Hash Chain**: SHA256-based verification system (previousHash → currentHash)
- **Domain Layers**: Geology, Climate, Species, Language, Culture, Political, etc.
- **Causality Tracking**: CausalEventId and CausalChainId for event relationships

**Pattern Analysis:**

```mermaid
graph TD
    A[WorldEvent] -->|Contains| B[EventType]
    A -->|Contains| C[DomainLayer]
    A -->|Contains| D[EntityType]
    A -->|Contains| E[EntityId]
    A -->|Contains| F[Payload]
    A -->|Links| G[PreviousHash]
    A -->|Links| H[CausalEventId]
    A -->|Links| I[CausalChainId]
```

### 1.2 Schema Management System

**Key Components:**

- **JSON Schema First**: All data structures defined in JSON Schema
- **QuickType Generation**: Automatic DTO generation from schemas
- **Versioning**: Schema versioning with migration support
- **Validation**: Pre-commit hooks and runtime validation

**Schema Organization:**

```
project/schemas/
├── world-event.schema.json       # Core event schema
├── world-parameters.schema.json  # World configuration
├── entities/                      # Entity schemas
├── events/                       # Event payload schemas
├── language/                     # Language system schemas
└── common/                       # Shared schemas
```

### 1.3 Graph Modeling System

**Key Components:**

- **ArangoDB Collections**: Document collections for entities
- **Edge Collections**: Relationships between entities
- **AQL Queries**: Graph traversal queries

**Graph Structure:**

```mermaid
graph TD
    A[Document Collections] -->|species| B[Species Nodes]
    A -->|languages| C[Language Nodes]
    A -->|cultures| D[Culture Nodes]
    A -->|settlements| E[Settlement Nodes]

    F[Edge Collections] -->|evolves_from| G[Ancestry Relationships]
    F -->|derived_from| H[Etymology Relationships]
    F -->|belongs_to| I[Ownership Relationships]
    F -->|triggered_by| J[Causality Relationships]
```

## 2. Existing Schema Patterns

### 2.1 Naming Conventions

**Files**: `kebab-case.schema.json` (e.g., `sound-shift.v1.schema.json`)
**Schema $id**: `https://sim-world.local/schemas/{name}/v{version}.schema.json`
**Definitions**: `PascalCase` matching C# type names

### 2.2 Envelope Structure (WorldEvent)

**Core Fields:**

- `id`: UUID for unique identification
- `worldId`: World identifier
- `schemaVersion`: Version for migration support
- `tick`: Canonical simulation tick
- `eventType`: Event type identifier
- `domainLayer`: Domain classification
- `entityType`: Entity classification
- `entityId`: Affected entity ID
- `payload`: Event-specific data
- `previousHash`: Hash chain linkage
- `hash`: Current event hash
- `causalEventId`: Immediate cause
- `causalChainId`: Causal chain grouping

### 2.3 Domain/Event Layering

**Canonical Layer Order:**

1. World (Genesis, epochs)
2. Spatial (Regions, boundaries)
3. Geology (Plates, terrain)
4. Climate (Temperature, rainfall)
5. Hydrology (Rivers, lakes)
6. Species (Organisms, evolution)
7. Culture (Cultures, traits)
8. Settlement (Towns, cities)
9. Political (States, wars)
10. Language (Languages, scripts)

**Causality Rules:**

- Events flow downward (higher layers cannot cause events in lower layers)
- Projectors execute in this order during replay

## 3. Existing Entity Relationships

### 3.1 Graph Patterns

**Evolutionary Ancestry:**

```json
{
  "_from": "species/megaslime_001",
  "_to": "species/slime_001",
  "speciationEventId": "evt_456",
  "tick": 10000,
  "speciationType": "allopatric"
}
```

**Etymology Chain:**

```json
{
  "_from": "lexemes/water_classical",
  "_to": "lexemes/water_proto",
  "soundChangeEventId": "evt_101",
  "ruleApplied": "*kw > qu / _",
  "tick": 5000
}
```

**Event Causality:**

```json
{
  "_from": "events/migration_evt",
  "_to": "events/drought_evt",
  "causalChainId": "chain_drought_cascade_001",
  "description": "Migration triggered by drought"
}
```

## 4. RFC-006 Specific Requirements

### 4.1 Culture Layer Requirements

**Entities:**

- `Culture` with traits, values, technology levels
- `CulturalTrait` with versioning and strength
- `TechLevel` enumeration (Paleolithic → Magical)

**Events:**

- `TraitEvolution`: Cultural trait changes
- `ValueShift`: Cultural value changes
- `CultureSplit`: Cultural divergence
- `MigrationStart`/`MigrationEnd`: Population movements

### 4.2 Political Layer Requirements

**Entities:**

- `State` with government types, stability, legitimacy
- `Settlement` with population dynamics
- `GovernmentType` and `SuccessionType` enumerations

**Events:**

- `SuccessionCrisis`: Leadership disputes
- `StateFormed`: Political entity creation
- `WarDeclared`/`TreatySigned`: Conflict resolution
- `PopulationGrowth`/`PopulationDecline`: Demographic changes

### 4.3 Graph Relationships

**Edge Collections:**

- `culture_splits_from`: Cultural ancestry
- `state_forms_from`: Political origins
- `belongs_to`: Membership relationships
- `at_war_with`/`allied_with`: Diplomatic relationships
- `trades_with`: Economic relationships

## 5. Integration Strategy

### 5.1 Alignment with Existing Patterns

**Schema Integration:**

- Follow existing schema naming conventions
- Use versioned schemas (v1, v2) for evolution
- Implement proper JSON Schema validation

**Event Integration:**

- Add new event types to WorldEvent enum
- Create domain-specific event payload schemas
- Implement causality tracking for cultural/political events

**Graph Integration:**

- Create new ArangoDB collections for Culture/Political entities
- Define appropriate edge collections for relationships
- Implement AQL queries for cultural/political analysis

### 5.2 Implementation Roadmap

```mermaid
gantt
    title RFC-006 Implementation Roadmap
    dateFormat  YYYY-MM-DD
    section Phase 1: Preparation (Current)
    Analysis & Documentation    :done,    des1, 2025-12-01, 2025-12-03
    section Phase 2: Schema Design
    Culture Entity Schemas      :         des2, 2025-12-04, 7d
    Political Entity Schemas    :         des3, 2025-12-11, 7d
    Event Payload Schemas       :         des4, 2025-12-18, 7d
    section Phase 3: Event Integration
    Event Type Registration      :         des5, 2025-12-25, 5d
    Event Handler Implementation :         des6, 2026-01-01, 10d
    section Phase 4: Graph Integration
    ArangoDB Collections Setup   :         des7, 2026-01-11, 5d
    Edge Relationships Setup    :         des8, 2026-01-16, 5d
    section Phase 5: Testing & Validation
    Unit Tests                   :         des9, 2026-01-21, 7d
    Integration Tests            :         des10, 2026-01-28, 7d
    Hash Chain Verification      :         des11, 2026-02-04, 3d
```

## 6. Key Patterns Discovered

### 6.1 Event Sourcing Patterns

**Significance Policy:**

- "Log what a historian would record" principle
- Significance scores (1-10) for event filtering
- Domain-specific significance thresholds

**Hash Chain Verification:**

- Deterministic canonical JSON serialization
- Sorted keys for consistent hashing
- Chain verification on critical operations

### 6.2 Schema Management Patterns

**Versioning Strategy:**

- Major version for breaking changes
- Minor version for backward-compatible additions
- Schema migration support

**Validation Patterns:**

- Pre-commit schema validation
- Runtime payload validation
- QuickType DTO generation

### 6.3 Graph Modeling Patterns

**Traversal Patterns:**

- `OUTBOUND` for ancestry queries
- `INBOUND` for descendant queries
- `ANY` for bidirectional relationships

**Indexing Strategy:**

- Hash indexes for document lookups
- Skiplist indexes for range queries
- Edge property indexes for filtering

## 7. Recommendations for RFC-006 Implementation

### 7.1 Schema Design Recommendations

**Culture Entity Schema:**

```json
{
  "$id": "https://sim-world.local/schemas/entities/culture.v1.schema.json",
  "title": "Culture",
  "type": "object",
  "required": ["id", "name", "languageId", "traits", "values", "techLevel"],
  "properties": {
    "id": { "type": "string" },
    "name": { "type": "string" },
    "languageId": { "type": "string" },
    "traits": {
      "type": "array",
      "items": { "$ref": "#/definitions/CulturalTrait" }
    },
    "values": { "type": "object" },
    "techLevel": { "$ref": "#/definitions/TechLevel" }
  }
}
```

**Political Event Schema:**

```json
{
  "$id": "https://sim-world.local/schemas/events/war-declared.v1.schema.json",
  "title": "WarDeclared",
  "type": "object",
  "required": ["targetStateId", "casusBelli", "aggressor"],
  "properties": {
    "targetStateId": { "type": "string" },
    "casusBelli": { "type": "string" },
    "aggressor": { "type": "boolean" }
  }
}
```

### 7.2 Event Integration Strategy

**Event Type Registration:**

```csharp
// Add to EventTypes.cs
public static class EventTypes
{
    // Existing events...
    public const string TraitEvolution = "TraitEvolution";
    public const string ValueShift = "ValueShift";
    public const string CultureSplit = "CultureSplit";
    public const string StateFormed = "StateFormed";
    public const string WarDeclared = "WarDeclared";
    public const string TreatySigned = "TreatySigned";
}
```

**Schema Registry Update:**

```csharp
// Add to EventSchemaRegistry.cs
private static readonly Dictionary<string, string> EventTypeToSchema = new()
{
    [EventTypes.TraitEvolution] = "trait-evolution.v1.schema.json",
    [EventTypes.StateFormed] = "state-formed.v1.schema.json",
    // ... other new events
};
```

### 7.3 Graph Integration Approach

**ArangoDB Collections:**

```javascript
// New collections needed
db.createCollection("cultures");
db.createCollection("states");
db.createCollection("settlements");

// New edge collections
db.createCollection("culture_splits_from");
db.createCollection("state_forms_from");
db.createCollection("at_war_with");
db.createCollection("allied_with");
```

**Index Setup:**

```javascript
// Document indexes
db.cultures.ensureIndex({ type: "hash", fields: ["name"] });
db.states.ensureIndex({ type: "hash", fields: ["name"] });

// Edge indexes
db.culture_splits_from.ensureIndex({ type: "skiplist", fields: ["_from"] });
db.at_war_with.ensureIndex({ type: "skiplist", fields: ["_from", "_to"] });
```

## 8. Conclusion

The analysis reveals a well-structured, event-driven architecture with clear patterns for extending the system. RFC-006 implementation should:

1. **Follow existing patterns** for schema design, event sourcing, and graph modeling
2. **Leverage the current infrastructure** including QuickType, ArangoDB, and hash chains
3. **Integrate seamlessly** with existing domain layers while maintaining proper causality
4. **Ensure traceability** through comprehensive event logging and graph relationships

The preparation phase has successfully identified all necessary patterns and requirements for implementing traceable culture and politics layers in Sim-World.
