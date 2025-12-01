# RFC-004: Canonical Time and Primordial Language

## Status: Draft
## Author: (Planning Document)
## Created: 2024-12-01
## Depends On: RFC-001, RFC-002

---

## 1. Overview

This RFC defines two foundational concepts for Sim-World:

1. **Canonical Time** - The absolute, monotonic time that drives all evolution
2. **Primordial Language** - The meta-language that exists before cultures, providing "true names"

These concepts separate the **simulation substrate** from **cultural constructs**.

---

## 2. Canonical Time

### 2.1 Design Principle

> **Time exists before calendars. Calendars are cultural inventions that map canonical time to human-meaningful periods.**

The simulation runs on **ticks** - an absolute, monotonic counter that:
- Starts at 0 (world genesis)
- Increments uniformly
- Is independent of any calendar system
- Drives ALL world evolution

### 2.2 Tick Semantics

```
Tick 0          → World Genesis
Tick 1-1M       → Geological formation (no life)
Tick 1M-10M     → Species evolution (no sentience)
Tick 10M+       → Cultures emerge, calendars invented
```

The **tick rate** can represent different real-time scales:
- 1 tick = 1,000 years (geological scale)
- 1 tick = 1 year (cultural scale)
- 1 tick = 1 day (detailed simulation)

But the tick itself is **unitless** - it's just an ordering.

### 2.3 Data Model

```csharp
/// <summary>
/// Canonical time - the absolute simulation clock.
/// All events, changes, and evolution are indexed by tick.
/// </summary>
public readonly record struct CanonicalTick(long Value) : IComparable<CanonicalTick>
{
    public static readonly CanonicalTick Genesis = new(0);
    
    public CanonicalTick Next() => new(Value + 1);
    public CanonicalTick Add(long delta) => new(Value + delta);
    
    public int CompareTo(CanonicalTick other) => Value.CompareTo(other.Value);
    
    public static bool operator <(CanonicalTick a, CanonicalTick b) => a.Value < b.Value;
    public static bool operator >(CanonicalTick a, CanonicalTick b) => a.Value > b.Value;
    // ... other operators
}
```

### 2.4 Calendars as Projections

Calendars are **cultural constructs** that project canonical ticks onto named periods:

```csharp
public interface ICalendar
{
    /// <summary>
    /// The tick when this calendar was invented/adopted.
    /// </summary>
    CanonicalTick OriginTick { get; }
    
    /// <summary>
    /// The culture that created this calendar.
    /// </summary>
    string? CultureId { get; }
    
    /// <summary>
    /// Convert a canonical tick to a calendar date string.
    /// Returns null if tick is before calendar origin.
    /// </summary>
    string? FormatDate(CanonicalTick tick);
    
    /// <summary>
    /// Parse a calendar date string to canonical tick.
    /// </summary>
    CanonicalTick? ParseDate(string dateString);
}

// Example: Elvish calendar invented at tick 10,500,000
public class ElvishCalendar : ICalendar
{
    public CanonicalTick OriginTick => new(10_500_000);
    public string? CultureId => "culture_elvish_highborn";
    
    public string? FormatDate(CanonicalTick tick)
    {
        if (tick < OriginTick) return null; // Before calendar existed
        
        var yearsSinceOrigin = tick.Value - OriginTick.Value;
        var age = yearsSinceOrigin / 3000;
        var yearInAge = yearsSinceOrigin % 3000;
        
        return $"Year {yearInAge} of the {OrdinalAge(age)} Age";
    }
}
```

### 2.5 Multiple Calendar Coexistence

At any given tick, multiple calendars may be active:

```
Tick 15,000,000:
├── Canonical: Tick 15,000,000
├── Elvish Calendar: "Year 1500 of the Second Age"
├── Dwarven Calendar: "Year of the Iron Crown, 847"
├── Human Calendar: "1247 After Founding"
└── (Ancient calendars may be extinct but still calculable)
```

### 2.6 Events Reference Canonical Time

All `WorldEvent` records use canonical ticks, never calendar dates:

```json
{
  "eventType": "SettlementFounded",
  "tick": 12500000,  // ← Canonical time
  "payload": {
    "settlementId": "settlement_riverdale",
    "foundedBy": "culture_human_river",
    "localDate": "Year 47 of King Aldric"  // ← Optional: cultural reference
  }
}
```

---

## 3. Primordial Language

### 3.1 Design Principle

> **The world has a language before any culture exists. All cultural languages are derived echoes of this primordial tongue.**

The **Primordial Language** (working names: "True Speech", "Ur-Tongue", "Divine Language") is:
- Created at tick 0 (or can be considered eternal)
- Not spoken by any mortal culture
- Contains the "true names" of all things
- The etymological root of all cultural languages

### 3.2 Philosophical Basis

This concept draws from:
- **Tolkien's Valarin** - Language of the Valar (gods)
- **Plato's Forms** - True essences behind appearances
- **Kabbalistic "Lashon HaKodesh"** - Divine language of creation
- **True Name magic** - Knowing something's true name grants power

### 3.3 Practical Benefits

| Benefit | Explanation |
|---------|-------------|
| **Consistent naming** | Mountains, rivers, species have stable "true names" before any culture names them |
| **Etymology tracking** | All words trace back to Primordial roots |
| **Pre-cultural lore** | World history can be narrated before cultures exist |
| **Magic system hook** | "True names" can be a gameplay/lore element |
| **Translation anchor** | Different cultures' words map to same Primordial concept |

### 3.4 Data Model

```csharp
/// <summary>
/// A word in the Primordial Language - the "true name" of a concept.
/// </summary>
public record PrimordialLexeme
{
    public required string Id { get; init; }           // "prim_water_001"
    
    /// <summary>
    /// The true phonological form in Primordial.
    /// This is the "root" from which all cultural words derive.
    /// </summary>
    public required string TrueForm { get; init; }     // "lîn" (with diacritics)
    
    /// <summary>
    /// The semantic meaning (English gloss for our reference).
    /// </summary>
    public required string Meaning { get; init; }      // "flowing water, river"
    
    /// <summary>
    /// Semantic field for categorization.
    /// </summary>
    public required SemanticField Field { get; init; } // WATER
    
    /// <summary>
    /// Tick when this concept was "named" (usually 0 for core vocabulary).
    /// </summary>
    public required CanonicalTick CreatedTick { get; init; }
    
    /// <summary>
    /// Whether this is a compound derived from other Primordial roots.
    /// </summary>
    public List<string>? CompoundOf { get; init; }
}
```

### 3.5 Cultural Language Derivation

When a culture's language forms, it "hears" Primordial imperfectly:

```
PRIMORDIAL: "lîn" (flowing water)
    │
    ├── Proto-Elvish (tick 10.5M): "lina" (initial borrowing)
    │   │
    │   ├── Classical Elvish: "lin" (vowel shortening)
    │   │   │
    │   │   └── Modern Elvish: "linvaar" (compound: lin + vaar "great")
    │   │
    │   └── Silvan Elvish: "lena" (vowel shift e←i)
    │
    └── Proto-Dwarven (tick 11M): "luhn" (different hearing)
        │
        └── Mountain Dwarven: "lun" (simplification)
```

### 3.6 Primordial Phonology

The Primordial Language has a **maximal phoneme inventory** - it contains all sounds that any cultural language might use:

```csharp
public static class PrimordialPhonology
{
    // Primordial has ALL possible phonemes
    // Cultural languages are subsets
    
    public static readonly string[] Consonants = new[]
    {
        // Stops
        "p", "b", "t", "d", "k", "g", "ʔ",
        // Fricatives  
        "f", "v", "θ", "ð", "s", "z", "ʃ", "ʒ", "x", "ɣ", "h",
        // Nasals
        "m", "n", "ŋ",
        // Liquids
        "l", "r", "ɾ", "ʀ",
        // Glides
        "w", "j",
        // ... etc
    };
    
    public static readonly string[] Vowels = new[]
    {
        "a", "e", "i", "o", "u",
        "ā", "ē", "ī", "ō", "ū",  // Long vowels
        "ə",                       // Schwa
        // ... etc
    };
}
```

### 3.7 True Names for World Features

Every generated terrain feature gets a Primordial name at creation:

```csharp
public class TerrainFeature
{
    public required string Id { get; init; }
    public required TerrainType Type { get; init; }
    public required CanonicalTick FormedTick { get; init; }
    
    /// <summary>
    /// The Primordial "true name" of this feature.
    /// Generated when the feature forms, before any culture.
    /// </summary>
    public required string PrimordialName { get; init; }  // "Kâroth-lîn" (Great River Mountain)
    
    /// <summary>
    /// Cultural names given by different peoples.
    /// Key = cultureId, Value = local name
    /// </summary>
    public Dictionary<string, string> CulturalNames { get; init; } = new();
}
```

### 3.8 Primordial Name Generation

```csharp
public interface IPrimordialNameGenerator
{
    /// <summary>
    /// Generate a Primordial true name for a concept.
    /// </summary>
    string GenerateTrueName(SemanticField field, params string[] modifiers);
    
    /// <summary>
    /// Generate a true name for a terrain feature based on its properties.
    /// </summary>
    string GenerateTerrainName(TerrainFeature feature);
    
    /// <summary>
    /// Generate a true name for a species based on its traits.
    /// </summary>
    string GenerateSpeciesName(Species species);
}

public class PrimordialNameGenerator : IPrimordialNameGenerator
{
    private readonly Dictionary<SemanticField, List<string>> _roots;
    
    public string GenerateTerrainName(TerrainFeature feature)
    {
        // Compose from Primordial roots based on feature properties
        var parts = new List<string>();
        
        if (feature.Elevation > 2000)
            parts.Add(GetRoot(SemanticField.EARTH, "high")); // "kâr"
        
        if (feature.HasRiver)
            parts.Add(GetRoot(SemanticField.WATER, "flowing")); // "lîn"
        
        if (feature.IsVolcanic)
            parts.Add(GetRoot(SemanticField.FIRE, "burning")); // "ûr"
        
        return string.Join("-", parts);  // "Kâr-lîn" (High River)
    }
}
```

### 3.9 Query: Etymology to Primordial Root

```aql
// Given a Modern Elvish word, trace to Primordial root
LET modernWord = DOCUMENT("lexemes", "lex_linvaar_modern_elvish")

FOR ancestor, edge, path IN 1..20 OUTBOUND modernWord derived_from
    LET isPrimordial = ancestor.languageId == "primordial"
    RETURN {
        form: ancestor.protoForm,
        language: DOCUMENT("languages", ancestor.languageId).name,
        soundChange: edge.soundChangeApplied,
        isPrimordial: isPrimordial
    }

// Result:
// { form: "linvaar", language: "Modern Elvish", soundChange: null, isPrimordial: false }
// { form: "lin", language: "Classical Elvish", soundChange: "compound-split", isPrimordial: false }
// { form: "lina", language: "Proto-Elvish", soundChange: "a-loss", isPrimordial: false }
// { form: "lîn", language: "Primordial", soundChange: "initial-borrowing", isPrimordial: true }
```

---

## 4. Integration: Time + Primordial Language

### 4.1 World Genesis Event

```json
{
  "id": "evt_genesis_001",
  "worldId": "world_001",
  "tick": 0,
  "eventType": "Genesis",
  "domainLayer": "World",
  "entityType": "World",
  "entityId": "world_001",
  "payload": {
    "seed": 12345678901234567890,
    "primordialVocabularySize": 500,
    "parameters": {
      "plateCount": 8,
      "simulationScale": "geological"
    }
  },
  "previousHash": null,
  "hash": "abc123..."
}
```

### 4.2 Terrain Formation (Pre-Cultural)

```json
{
  "eventType": "TerrainFormed",
  "tick": 500000,
  "domainLayer": "Geology",
  "entityType": "TerrainFeature",
  "entityId": "terrain_mountain_001",
  "payload": {
    "type": "Mountain",
    "elevation": 4500,
    "primordialName": "Kâroth-ûr",
    "meaning": "Great Fire Mountain (volcano)",
    "position": { "x": 145.3, "y": 67.2 }
  }
}
```

Note: No culture exists at tick 500,000, but the mountain already has its "true name".

### 4.3 Culture Discovers Feature

```json
{
  "eventType": "FeatureNamed",
  "tick": 11000000,
  "domainLayer": "Culture",
  "entityType": "TerrainFeature",
  "entityId": "terrain_mountain_001",
  "payload": {
    "cultureId": "culture_elvish_highborn",
    "culturalName": "Orodruin",
    "derivedFrom": "Kâroth-ûr → Elvish phonology",
    "localMeaning": "Mountain of Fire"
  }
}
```

---

## 5. Schema Updates

### 5.1 WorldEvent Schema Addition

```json
{
  "properties": {
    "tick": {
      "type": "integer",
      "minimum": 0,
      "description": "Canonical simulation tick (not calendar time)"
    },
    "calendarReferences": {
      "type": ["object", "null"],
      "description": "Optional cultural calendar representations",
      "additionalProperties": {
        "type": "string"
      }
    }
  }
}
```

### 5.2 New Collection: `primordial_lexemes`

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/primordial-lexeme.schema.json",
  "title": "PrimordialLexeme",
  "type": "object",
  "required": ["id", "trueForm", "meaning", "semanticField", "createdTick"],
  "properties": {
    "id": { "type": "string" },
    "trueForm": { 
      "type": "string",
      "description": "The 'true name' in Primordial phonology"
    },
    "meaning": { "type": "string" },
    "semanticField": { "type": "string" },
    "createdTick": { "type": "integer" },
    "compoundOf": {
      "type": ["array", "null"],
      "items": { "type": "string" }
    }
  }
}
```

---

## 6. Implications

### 6.1 For World Building
- Every mountain, river, species has a name from tick 0
- Cultures "discover" these names, filtered through their phonology
- Different cultures may have wildly different names for the same feature
- Scholars/mages might seek "true names" for power

### 6.2 For Language Evolution
- All etymology traces to Primordial roots
- Sound changes are transformations from Primordial
- Loanwords can be traced through Primordial connections
- "Cognates" across language families share Primordial ancestors

### 6.3 For Magic/Lore Systems
- Knowing a thing's "true name" could grant power
- Ancient languages are "closer" to Primordial
- Lost knowledge = lost connection to true names
- Divine beings speak Primordial directly

---

## 7. Summary

| Concept | Description |
|---------|-------------|
| **Canonical Tick** | Absolute simulation time, drives all evolution |
| **Calendar** | Cultural projection of ticks to named periods |
| **Primordial Language** | Meta-language existing from tick 0, source of all words |
| **True Name** | Primordial name of any entity, exists before cultural naming |
| **Cultural Language** | Derived from Primordial via sound changes + imperfect hearing |

This design:
- Separates simulation substrate from cultural constructs
- Provides consistent naming before cultures exist
- Enables deep etymology tracking
- Opens magic/lore possibilities
- Keeps hash-chain as the primary traceability mechanism

---

*This RFC refines the philosophical foundation. Implementation details in RFC-001, RFC-002, RFC-003.*
