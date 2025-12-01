# RFC-006: Traceable Culture & Politics

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Depends On: RFC-001, RFC-002, RFC-003

---

## 1. Overview

This RFC defines the **Traceable Culture & Politics** system for Sim-World. It models the rise and fall of civilizations, not as static map painting, but as a **causal chain of events** driven by environmental pressures and social dynamics.

Key concepts:

- **Cultures** are organic, evolving entities that split and merge.
- **States** are political overlays on top of cultures.
- **History** is the log of their interactions (Wars, Treaties, Migrations).

---

## 2. Culture Layer

### 2.1 Culture Entity

A Culture represents a shared set of values, technology, and language.

#### Data Model (ArangoDB `cultures` collection)

```csharp
public record Culture
{
    public required string Id { get; init; }           // "culture_elvish_highborn"
    public required string Name { get; init; }         // "High Elves"
    public required string ParentCultureId { get; init; } // "culture_proto_elvish"

    // Core Attributes
    public required string LanguageId { get; init; }   // Link to RFC-003

    /// <summary>
    /// Cultural traits with versioning.
    /// Traits are mutable over time via TraitEvolution events.
    /// </summary>
    public required List<CulturalTrait> Traits { get; init; }

    /// <summary>
    /// Cultural values on sliding scales.
    /// These evolve via ValueShift events.
    /// </summary>
    public required Dictionary<string, float> Values { get; init; } // { "Authority": 0.8, "Tradition": 0.9 }

    // Technology
    public required TechLevel TechLevel { get; init; }

    // History
    public required CanonicalTick FormedTick { get; init; }
}

/// <summary>
/// Technology level defining a culture's capabilities.
/// </summary>
 public enum TechLevel
{
    Paleolithic,    // Stone tools, hunter-gatherer
    Neolithic,      // Agriculture, pottery
    BronzeAge,      // Bronze metallurgy, early cities
    IronAge,        // Iron metallurgy, empires
    Classical,      // Advanced iron, philosophy, engineering
    Medieval,       // Feudal systems, castles
    Renaissance,    // Early science, exploration
    Industrial,     // Steam power, factories
    Modern,         // Electricity, mass production
    Magical         // Fantasy tech level with magic integration
}

/// <summary>
/// A versioned cultural trait that can evolve over time.
/// </summary>
public record CulturalTrait
{
    public required string Id { get; init; }           // "trait_maritime"
    public required string Name { get; init; }         // "Maritime"
    public required float Strength { get; init; }      // 0.0 to 1.0 (how central to culture)
    public required CanonicalTick AcquiredTick { get; init; }  // When trait was adopted
    public required string? SourceCultureId { get; init; }     // If borrowed from another culture
}
```

### 2.2 Cultural Events

#### Event: `TraitEvolution`

Occurs when a cultural trait strengthens, weakens, or transforms.

```json
{
  "eventType": "TraitEvolution",
  "tick": 10550000,
  "domainLayer": "Culture",
  "entityType": "Culture",
  "entityId": "culture_high_elves",
  "payload": {
    "traitId": "trait_maritime",
    "changeType": "Strengthened",
    "oldStrength": 0.5,
    "newStrength": 0.8,
    "cause": "CoastalExpansion"
  }
}
```

#### Event: `ValueShift`

Occurs when cultural values shift (e.g., becoming more authoritarian).

```json
{
  "eventType": "ValueShift",
  "tick": 10600000,
  "domainLayer": "Culture",
  "entityType": "Culture",
  "entityId": "culture_high_elves",
  "payload": {
    "value": "Tradition",
    "oldValue": 0.7,
    "newValue": 0.9,
    "cause": "ExternalThreat"
  }
}
```

#### Event: `CultureSplit`

Occurs when a sub-group diverges (e.g., due to migration or religious schism).

```json
{
  "eventType": "CultureSplit",
  "tick": 10500000,
  "domainLayer": "Culture",
  "entityType": "Culture",
  "entityId": "culture_wood_elves",
  "payload": {
    "parentCultureId": "culture_high_elves",
    "reason": "ReligiousSchism",
    "divergenceTraits": ["ForestDwelling", "Isolationist"],
    "newLanguageId": "lang_silvan_elvish" // RFC-003
  },
  "causalEventId": "evt_schism_001"
}
```

#### Event: `MigrationStart` / `MigrationEnd`

Tracks the movement of a people.

```json
{
  "eventType": "MigrationStart",
  "tick": 10600000,
  "domainLayer": "Culture",
  "entityType": "Culture",
  "entityId": "culture_human_nomad",
  "payload": {
    "fromRegion": "region_steppes",
    "targetRegion": "region_fertile_valley",
    "cause": "Drought" // Linked to RFC-005 Climate event
  }
}
```

---

## 3. Political Layer

### 3.1 State Entity

A State is a political organization (Kingdom, Republic, Tribe) that claims territory.

#### Data Model (ArangoDB `states` collection)

```csharp
public record State
{
    public required string Id { get; init; }           // "state_gondor"
    public required string Name { get; init; }
    public required string PrimaryCultureId { get; init; }
    public required GovernmentType Government { get; init; } // Monarchy, Republic, Theocracy

    public required string CapitalSettlementId { get; init; }
    public required List<string> ControlledRegionIds { get; init; }

    // Government Complexity (for deeper political simulation)
    /// <summary>
    /// Rules for leadership succession.
    /// </summary>
    public required SuccessionType Succession { get; init; }  // Hereditary, Elective, Conquest

    /// <summary>
    /// Measure of government stability (0.0 = civil war imminent, 1.0 = rock solid).
    /// </summary>
    public required float Stability { get; init; }

    /// <summary>
    /// Legitimacy of the current ruler/government (0.0 = usurper, 1.0 = divine mandate).
    /// </summary>
    public required float Legitimacy { get; init; }

    /// <summary>
    /// Administrative capacity (affects tax collection, army size, etc.).
    /// </summary>
    public required int BureaucracyLevel { get; init; }  // 1-10

    /// <summary>
    /// Economic base for taxation.
    /// </summary>
    public required float TaxBase { get; init; }

    /// <summary>
    /// Military doctrine affecting combat.
    /// </summary>
    public required MilitaryDoctrine? MilitaryDoctrine { get; init; }
}

public enum SuccessionType { Hereditary, Elective, Theocratic, Conquest, Meritocratic }
public enum MilitaryDoctrine { Defensive, Offensive, Naval, Guerrilla, Diplomatic }
```

### 3.2 Political Events

#### Event: `SuccessionCrisis`

Occurs when succession rules are unclear or contested.

```json
{
  "eventType": "SuccessionCrisis",
  "tick": 12100000,
  "domainLayer": "Political",
  "entityType": "State",
  "entityId": "state_kingdom_of_men",
  "payload": {
    "cause": "RulerDeath",
    "claimants": ["char_prince_a", "char_prince_b", "char_general_c"],
    "stabilityDrop": -0.4,
    "legitimacyDisputed": true
  }
}
```

#### Event: `StateFormed`

The unification of tribes or declaration of a new nation.

```json
{
  "eventType": "StateFormed",
  "tick": 12000000,
  "domainLayer": "Political",
  "entityType": "State",
  "entityId": "state_kingdom_of_men",
  "payload": {
    "founder": "char_king_arthur", // Optional: Great Person
    "government": "Monarchy",
    "capital": "settlement_camelot",
    "unificationMethod": "Diplomacy"
  }
}
```

#### Event: `WarDeclared`

The start of a conflict.

```json
{
  "eventType": "WarDeclared",
  "tick": 12050000,
  "domainLayer": "Political",
  "entityType": "State",
  "entityId": "state_kingdom_of_men",
  "payload": {
    "targetStateId": "state_orc_horde",
    "casusBelli": "TerritorialDispute",
    "aggressor": true
  }
}
```

#### Event: `TreatySigned`

The resolution of conflict or alliance.

```json
{
  "eventType": "TreatySigned",
  "tick": 12055000,
  "domainLayer": "Political",
  "entityType": "State",
  "entityId": "state_kingdom_of_men",
  "payload": {
    "partnerStateId": "state_elf_kingdom",
    "treatyType": "Alliance", // Peace, Trade, Alliance
    "terms": ["MutualDefense", "OpenBorders"]
  }
}
```

---

## 4. Settlement Layer

### 4.1 Settlement Entity

Towns, cities, and villages.

#### Data Model (ArangoDB `settlements` collection)

```csharp
public record Settlement
{
    public required string Id { get; init; }
    public required string Name { get; init; }         // "Rivendell"
    public required string RegionId { get; init; }
    public required string CultureId { get; init; }

    public required int Population { get; init; }
    public required SettlementType Type { get; init; } // Village, City, Fortress

    // Population dynamics
    public required float GrowthRate { get; init; }    // Annual growth rate
    public required int CarryingCapacity { get; init; } // Max sustainable population
    public required CanonicalTick LastPopulationTick { get; init; } // When population was last updated
}
```

### 4.2 Settlement Events

#### Event: `SettlementFounded`

```json
{
  "eventType": "SettlementFounded",
  "tick": 11500000,
  "domainLayer": "Culture",
  "entityType": "Settlement",
  "entityId": "settlement_rivendell",
  "payload": {
    "founderCulture": "culture_high_elves",
    "location": { "x": 120, "y": 45 },
    "initialPopulation": 500,
    "nameMeaning": "Deep Valley of the Cleft" // Linked to Primordial/Language
  }
}
```

#### Event: `PopulationGrowth`

Occurs when population increases significantly.

```json
{
  "eventType": "PopulationGrowth",
  "tick": 11600000,
  "domainLayer": "Settlement",
  "entityType": "Settlement",
  "entityId": "settlement_rivendell",
  "payload": {
    "oldPopulation": 500,
    "newPopulation": 2000,
    "cause": "Immigration",
    "growthRate": 0.15
  }
}
```

#### Event: `PopulationDecline`

Occurs when population decreases significantly.

```json
{
  "eventType": "PopulationDecline",
  "tick": 12500000,
  "domainLayer": "Settlement",
  "entityType": "Settlement",
  "entityId": "settlement_laketown",
  "payload": {
    "oldPopulation": 5000,
    "newPopulation": 1200,
    "cause": "DragonAttack",
    "mortalityRate": 0.76
  }
}
```

#### Event: `SettlementDestroyed` / `SettlementRebuilt`

```json
{
  "eventType": "SettlementDestroyed",
  "tick": 12500050,
  "domainLayer": "Settlement",
  "entityType": "Settlement",
  "entityId": "settlement_dale",
  "payload": {
    "cause": "DragonAttack",
    "finalPopulation": 0,
    "lifespan": 1000000
  }
}
```

---

## 5. Event Type Summary

For quick reference, here are the event types organized by layer:

| Layer          | Event Types                                                                                    |
| -------------- | ---------------------------------------------------------------------------------------------- |
| **Culture**    | CultureSplit, TraitEvolution, ValueShift, MigrationStart, MigrationEnd                         |
| **State**      | StateFormed, SuccessionCrisis, WarDeclared, TreatySigned, GovernmentChange                     |
| **Settlement** | SettlementFounded, PopulationGrowth, PopulationDecline, SettlementDestroyed, SettlementRebuilt |

> **Note**: For the authoritative list of all event types, see RFC-001 Appendix B.

---

## 6. Graph Relationships (ArangoDB)

The power of this system lies in the graph edges:

1.  **`belongs_to`**: Settlement -> Culture, Culture -> State
2.  **`at_war_with`**: State -> State (with `startTick` property)
3.  **`allied_with`**: State -> State
4.  **`trades_with`**: Settlement -> Settlement (Trade Route)

### Example AQL Query: "Why are we at war?"

```aql
// Find the WarDeclared event that started the current conflict
FOR war IN events
  FILTER war.eventType == "WarDeclared"
  FILTER war.entityId == "state_gondor"
  FILTER war.payload.targetStateId == "state_mordor"
  SORT war.tick DESC
  LIMIT 1
  RETURN {
    reason: war.payload.casusBelli,
    date: war.tick
  }
```

### Example AQL Query: "Cultural Ancestry"

```aql
// Trace culture back to root
FOR v, e, p IN 1..10 OUTBOUND "cultures/wood_elves" culture_splits_from
  RETURN v.name
// Result: ["High Elves", "Proto-Elves", "Primordial Wanderers"]
```

### 6.3 Edge Naming Conventions

For consistency across the graph, use these edge collection names:

| Edge Collection       | From → To                             | Description                        |
| --------------------- | ------------------------------------- | ---------------------------------- |
| `culture_splits_from` | Culture → Culture                     | Cultural divergence                |
| `state_forms_from`    | State → Culture                       | State originating from culture     |
| `belongs_to`          | Settlement → Culture, Culture → State | Membership/ownership               |
| `at_war_with`         | State → State                         | Active conflict (with `startTick`) |
| `allied_with`         | State → State                         | Alliance relationship              |
| `trades_with`         | Settlement → Settlement               | Trade routes                       |
| `located_in`          | Settlement → Region                   | Geographic location                |

### 6.4 Edge Disambiguation

The `belongs_to` edge is used for multiple relationship types. Disambiguation:

**Option A: Infer from `_from` prefix**

```aql
// Settlement → Culture
FOR v, e IN 1 OUTBOUND "settlements/rivendell" belongs_to
  FILTER STARTS_WITH(e._from, "settlements/")
  RETURN v

// Culture → State
FOR v, e IN 1 OUTBOUND "cultures/high_elves" belongs_to
  FILTER STARTS_WITH(e._from, "cultures/")
  RETURN v
```

**Option B: Explicit `kind` field on edge**

```json
{
  "_from": "settlements/rivendell",
  "_to": "cultures/high_elves",
  "kind": "SettlementToCulture",
  "since": 50000
}
```

> **Recommendation**: Use Option A (prefix inference) for simplicity. The `_from` collection name is always unambiguous.

---

## 7. Integration with Other Layers

- **Language (RFC-003)**: Every Culture has a `LanguageId`. When a Culture splits, the Language often splits too (creating a new Dialect/Language).
- **Geology (RFC-005)**: Migrations are often triggered by Climate events (Drought, Ice Age). Settlements are founded based on Geography (Rivers, Resources).
- **Primordial (RFC-004)**: Settlement names are often derived from the Primordial name of the location (e.g., "Rivendell" from "Imladris" from Primordial roots).

---

## 8. Summary

RFC-006 provides the **social fabric** of the Traceable World. By logging cultural and political events in the hash chain, we create a world where **history is not just flavor text**, but a queryable, causal graph of interactions that explains the current state of the map.
