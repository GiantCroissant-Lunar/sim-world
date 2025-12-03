# Technical Plan: Canonical Time, Space & Primordial Language

**Feature Name**: Canonical Time, Space & Primordial Language
**Based on Spec**: `.specify/specs/canonical-time-space-primordial/spec.md`
**RFC Reference**: `docs/rfcs/004-canonical-time-primordial-language.md`
**Created**: 2025-12-02
**Status**: Draft

---

## 1. Technical Approach

### 1.1 Architecture Overview

This RFC implements **three substrate layers** that sit beneath all domain systems:

```
┌─────────────────────────────────────────────────────────────┐
│                    DOMAIN LAYERS (1-10)                      │
│  Language, Culture, Settlement, Species, Climate, etc.       │
└────────────────────┬────────────────────────────────────────┘
                     │ Uses substrate types
                     ▼
┌─────────────────────────────────────────────────────────────┐
│                  SUBSTRATE LAYER (RFC-004)                   │
│                                                              │
│  ┌──────────────┐  ┌──────────────┐  ┌─────────────────┐   │
│  │ CANONICAL    │  │ CANONICAL    │  │ PRIMORDIAL      │   │
│  │ TIME         │  │ SPACE        │  │ LANGUAGE        │   │
│  │              │  │              │  │                 │   │
│  │ - Tick       │  │ - Length     │  │ - Lexemes       │   │
│  │ - Calendar   │  │ - Area       │  │ - Phonology     │   │
│  │              │  │ - Scale      │  │ - True Names    │   │
│  └──────────────┘  └──────────────┘  └─────────────────┘   │
└─────────────────────────────────────────────────────────────┘
                     │
                     ▼
┌─────────────────────────────────────────────────────────────┐
│                  EVENT SOURCING (RFC-002)                    │
│  WorldEvent with tick, hash, previousHash                    │
└─────────────────────────────────────────────────────────────┘
```

### 1.2 Key Design Principles

#### Principle 1: Substrate Before Culture

**Time exists before calendars. Space exists before maps. Language exists before cultures.**

All three systems provide the "reality" that cultural systems project onto:

- Tick → Calendar (Elvish "Year 1500 of Second Age")
- Canonical Length → Map Legend (Elvish "10 leagues")
- Primordial Lexeme → Cultural Word (Primordial "lîn" → Elvish "lin")

#### Principle 2: Value Types for Substrate

Canonical types are **value types** (readonly record structs), not reference types:

- `CanonicalTick(long Value)` - wraps tick as strong type
- `CanonicalLength(double Value)` - wraps length as strong type
- `CanonicalArea(double Value)` - wraps area as strong type

Benefits:

- Type safety (can't accidentally add tick + length)
- Stack allocation (no GC pressure)
- Immutable (thread-safe)
- Explicit conversions required

#### Principle 3: Contracts Only, No Behavior

Substrate types go in `SimWorld.Abstractions` (contracts), not plugins:

- No dependencies on ECS, ArangoDB, or other plugins
- Pure data types + interfaces
- Behavior (calendar formatting, name generation) goes in plugins

### 1.3 Technology Choices

| Component              | Technology                         | Rationale                             |
| ---------------------- | ---------------------------------- | ------------------------------------- |
| **Value Types**        | `readonly record struct`           | Immutable, stack-allocated, type-safe |
| **Calendar System**    | Hybrid: ICalendar interface + JSON | Code for complex, JSON for simple     |
| **Primordial Storage** | ArangoDB `primordial_lexemes`      | Graph traversal for etymology         |
| **Calendar Storage**   | ArangoDB `calendars`               | Queryable, versioned                  |
| **Name Generation**    | Markov-like composition            | Deterministic, seed-based             |
| **Unit Conversion**    | Extension methods                  | Clean syntax, no allocations          |

### 1.4 Key Decisions

#### Decision 1: Tick as Long vs Custom Type

**Choice**: `CanonicalTick(long Value)` wrapper
**Rationale**: Type safety prevents mixing with other longs, still efficient
**Alternative Rejected**: Raw `long` everywhere (error-prone)

#### Decision 2: Calendar as Interface vs JSON

**Choice**: Hybrid - ICalendar interface + optional JSON definition
**Rationale**: Code for complex (Mayan, lunisolar), JSON for simple (era-based)
**Alternative Rejected**: JSON-only (not powerful enough for complex calendars)

#### Decision 3: Primordial as Separate Collection vs Language

**Choice**: Separate `primordial_lexemes` collection
**Rationale**: Primordial is conceptually different (eternal, no evolution)
**Alternative Rejected**: Primordial as special language (confusing semantics)

#### Decision 4: Scale Per-World vs Global

**Choice**: Per-world `CanonicalScale` in world metadata
**Rationale**: Different worlds can represent different scales
**Alternative Rejected**: Global scale (all worlds same scale - too rigid)

#### Decision 5: Extent for Tiles vs Dynamic Calculation

**Choice**: `CanonicalExtent` in world metadata
**Rationale**: BruTile needs fixed extent for tile schema
**Alternative Rejected**: Calculate extent from regions (changes over time)

---

## 2. Implementation Phases

### Phase 1: Canonical Time Foundation (3-4 days)

**Goal**: Implement CanonicalTick value type and basic calendar system

**Tasks**:

1. Create CanonicalTick value type

   - `readonly record struct CanonicalTick(long Value)`
   - Comparison operators, arithmetic methods
   - Genesis constant, Next(), Add()

2. Create ICalendar interface

   - FormatDate(CanonicalTick) → string?
   - ParseDate(string) → CanonicalTick?
   - OriginTick, CultureId properties

3. Create CalendarDefinition model (JSON-driven)

   - CalendarEra, CalendarCycle, LeapRules sub-models
   - JSON schema for calendar definitions

4. Implement simple calendar example (ElvishCalendar)

   - Code-based implementation of ICalendar
   - Era support, year formatting

5. Unit tests
   - Test tick comparison and arithmetic
   - Test calendar formatting (tick → date)
   - Test calendar parsing (date → tick)
   - Test date before calendar origin returns null

**Complexity**: Simple
**Dependencies**: None
**Output**: CanonicalTick type, ICalendar interface, CalendarDefinition schema, ElvishCalendar example

---

### Phase 2: Canonical Space Foundation (3-4 days)

**Goal**: Implement CanonicalLength, CanonicalArea, and CanonicalScale

**Tasks**:

1. Create CanonicalLength value type

   - `readonly record struct CanonicalLength(double Value)`
   - Arithmetic operators (+, -, \*, comparison)
   - Zero constant

2. Create CanonicalArea value type

   - `readonly record struct CanonicalArea(double Value)`
   - Factory methods: FromSquare, FromRectangle
   - ToEquivalentSquareSide()

3. Create CanonicalExtent value type

   - `readonly record struct CanonicalExtent(MinX, MinY, MaxX, MaxY)`
   - Width, Height properties
   - UnitSquare, Centered(radius) presets

4. Create CanonicalScale model

   - lengthInMeters, worldRadius, gravity, surfaceArea, worldExtent
   - JSON schema for canonical scale

5. Create CanonicalScaleExtensions utility

   - ToMeters, FromMeters
   - ToSquareMeters, ToSquareKilometers, ToKilometers
   - Extension methods for clean syntax

6. Unit tests
   - Test length/area arithmetic
   - Test scale conversions (canonical ↔ meters)
   - Test round-trip accuracy
   - Test extent calculations

**Complexity**: Simple
**Dependencies**: None
**Output**: CanonicalLength, CanonicalArea, CanonicalExtent types, CanonicalScale model, conversion utilities

---

### Phase 3: Primordial Language Foundation (4-5 days)

**Goal**: Define Primordial phonology and lexeme model

**Tasks**:

1. Create PrimordialPhonology static class

   - 24 consonants (IPA)
   - 10 vowels (5 short + 5 long)
   - 6 diphthongs
   - DeriveSubset(complexity, rng) for cultural languages

2. Create PrimordialLexeme model

   - id, trueForm, meaning, semanticField, createdTick, compoundOf
   - JSON schema for primordial lexemes

3. Create IPrimordialNameGenerator interface

   - GenerateTrueName(SemanticField, modifiers)
   - GenerateTerrainName(TerrainFeature)
   - GenerateSpeciesName(Species)

4. Implement PrimordialNameGenerator

   - Root lexeme selection by semantic field
   - Compound name composition
   - Deterministic generation (seed-based)

5. Unit tests
   - Test phonology subset derivation
   - Test name generation determinism
   - Test semantic field mapping
   - Test compound name composition

**Complexity**: Medium
**Dependencies**: Phase 1 (CanonicalTick for createdTick)
**Output**: PrimordialPhonology, PrimordialLexeme model, IPrimordialNameGenerator interface, PrimordialNameGenerator implementation

---

### Phase 4: Calendar System Implementation (5-6 days)

**Goal**: Implement JSON-driven calendar system and storage

**Tasks**:

1. Create calendar JSON schema

   - calendar-definition.schema.json
   - Support for eras, cycles, leap rules

2. Create CalendarInterpreter service

   - Load CalendarDefinition from JSON
   - Implement ICalendar based on definition
   - Handle era transitions, leap years

3. Create ArangoDB calendar storage

   - `calendars` document collection
   - CalendarRepository: Create, Get, GetByCulture
   - Store calendar definitions as JSON documents

4. Create CalendarService

   - GetCalendar(calendarId)
   - FormatTickForCulture(tick, cultureId) - uses culture's calendar
   - GetActiveCalendarsAt(tick) - calendars that exist at this tick

5. Integration tests
   - Test calendar creation and storage
   - Test multi-calendar formatting (same tick, different calendars)
   - Test calendar retrieval by culture

**Complexity**: Medium
**Dependencies**: Phase 1 (ICalendar interface)
**Output**: CalendarInterpreter, ArangoDB calendar storage, CalendarService

---

### Phase 5: Spatial Integration (4-5 days)

**Goal**: Integrate canonical space with WorldMetadata and domain rules

**Tasks**:

1. Update WorldMetadata schema

   - Add canonicalScale field
   - Add worldExtent field
   - Update world metadata JSON schema

2. Create WorldScaleService

   - Get scale for world
   - Convert canonical ↔ display units
   - Provide scale-appropriate formatting

3. Create RealWorldImporter utility

   - ImportElevation(meters) → CanonicalLength
   - ImportDistanceKm(km) → CanonicalLength
   - ImportAreaKm2(km²) → CanonicalArea

4. Create BuildWorldBridge

   - ToCanonicalLength(buildWorldValue)
   - ToCanonicalArea(buildWorldArea)
   - ToRegionGeometry(HierarchicalVoronoiCell)

5. Update domain rules to use canonical units

   - SettlementRules.MinTownSpacing → CanonicalLength
   - GeologyRules.ErosionCellSize → CanonicalLength
   - GeologyRules.MaxMountainHeight → CanonicalLength

6. Integration tests
   - Test world scale configuration
   - Test real-world data import
   - Test build-world bridge conversion
   - Test domain rules using canonical units

**Complexity**: Medium
**Dependencies**: Phase 2 (CanonicalLength, CanonicalScale)
**Output**: WorldScaleService, RealWorldImporter, BuildWorldBridge, updated domain rules

---

### Phase 6: Primordial Storage & Etymology (5-6 days)

**Goal**: Implement Primordial lexeme storage and etymology tracking

**Tasks**:

1. Create ArangoDB primordial_lexemes collection

   - Document collection for Primordial vocabulary
   - Indexes on semanticField, createdTick

2. Create PrimordialLexemeRepository

   - Create, Get, GetBySemanticField
   - GetAll (for full vocabulary)

3. Update language etymology system

   - Extend `lexeme_derives_from` edges to support Primordial sources
   - Cultural lexeme can point to primordial_lexemes collection
   - Update etymology queries to traverse to Primordial roots

4. Create PrimordialVocabularyGenerator

   - GenerateVocabulary(seed, size) → 500 Primordial lexemes
   - Cover all semantic fields
   - Generate at world genesis (tick 0)

5. Update EtymologyService

   - GetEtymologyChain - traverses to Primordial
   - Flag isPrimordial on terminal nodes
   - FindCognatesViaPrimordial(primordialLexemeId)

6. Integration tests
   - Test Primordial lexeme storage
   - Test etymology traversal to Primordial
   - Test cognate discovery via shared Primordial root
   - Test vocabulary generation completeness

**Complexity**: Complex
**Dependencies**: Phase 3 (PrimordialLexeme model), RFC-003 (language system)
**Output**: PrimordialLexemeRepository, PrimordialVocabularyGenerator, updated EtymologyService

---

### Phase 7: Entity True Names (4-5 days)

**Goal**: Assign Primordial true names to terrain, species, and other entities

**Tasks**:

1. Update TerrainFeature model

   - Add primordialName field
   - Add culturalNames dictionary

2. Update Species model

   - Add primordialName field
   - Add culturalNames dictionary

3. Extend PrimordialNameGenerator

   - GenerateTerrainName implementation
   - GenerateSpeciesName implementation
   - Use entity properties for name composition

4. Create FeatureNamingSystem

   - ECS system for cultural naming
   - FeatureNamed event emission
   - Track culturalNames dictionary updates

5. Update terrain and species events

   - TerrainFormed event includes primordialName
   - SpeciesEmergence event includes primordialName
   - FeatureNamed event tracks cultural naming

6. Integration tests
   - Test terrain receives Primordial name at formation
   - Test species receives Primordial name at emergence
   - Test cultural naming adds to culturalNames dictionary
   - Test name generation determinism

**Complexity**: Medium
**Dependencies**: Phase 6 (Primordial name generator)
**Output**: Entity models with true names, FeatureNamingSystem, updated events

---

### Phase 8: Event Schema Updates (2-3 days)

**Goal**: Update WorldEvent and related schemas for substrate support

**Tasks**:

1. Update world-event.schema.json

   - Ensure tick field (long) properly documented
   - Add calendarReferences field (optional object)
   - Update examples with canonical time

2. Create genesis event schema

   - Add primordialVocabularySize field
   - Add canonicalScale field
   - Update genesis payload structure

3. Create terrain-formed event schema

   - Add primordialName field
   - Add meaning field
   - Document pre-cultural events

4. Create feature-named event schema

   - Add culturalName field
   - Add derivedFrom field
   - Add localMeaning field

5. Create calendar-created event schema

   - Add calendar definition payload
   - Document calendar origin tick

6. Unit tests
   - Validate all schemas
   - Test event serialization/deserialization
   - Test hash computation includes canonical fields

**Complexity**: Simple
**Dependencies**: All previous phases
**Output**: Updated event schemas, new event type schemas

---

### Phase 9: Tile Schema Integration (3-4 days)

**Goal**: Integrate CanonicalExtent with BruTile for map rendering

**Tasks**:

1. Create WorldTileSchema

   - Implements BruTile ITileSchema
   - Uses CanonicalExtent from world metadata
   - Maps canonical coords to tile XYZ indices
   - Custom SRS: "SIMWORLD:1"

2. Create TileCoordinateMapper

   - CanonicalToTile(CanonicalLength x, y, zoom) → (tileX, tileY)
   - TileToCanonical(tileX, tileY, zoom) → (x, y)

3. Create TileRenderer integration

   - Query regions by tile extent
   - Render terrain, settlements, etc. to tiles
   - Support zoom levels 0-10

4. Integration tests
   - Test canonical extent to tile mapping
   - Test tile generation at various zooms
   - Test coordinate round-trip accuracy
   - Test tile coverage completeness

**Complexity**: Medium
**Dependencies**: Phase 5 (CanonicalExtent), BruTile library
**Output**: WorldTileSchema, TileCoordinateMapper, tile rendering integration

---

### Phase 10: Testing & Documentation (3-4 days)

**Goal**: Comprehensive testing and documentation

**Tasks**:

1. Oracle tests for calendar systems

   - Canonical test data for known calendars
   - Verify date formatting accuracy
   - Verify parsing accuracy
   - Test edge cases (leap years, era transitions)

2. Oracle tests for etymology chains

   - Canonical test data for Primordial etymology
   - Verify chain traversal correctness
   - Verify cognate discovery

3. Performance benchmarks

   - Tick comparison: < 10ns
   - Calendar formatting: < 1ms
   - Unit conversion: < 1μs
   - Etymology query: < 50ms

4. Documentation

   - Comprehensive XML comments for all public APIs
   - Usage examples for each substrate system
   - Integration guide for domain systems
   - Migration guide for existing code

5. End-to-end tests
   - World genesis with canonical scale
   - Terrain formation with Primordial names
   - Calendar creation and cultural naming
   - Multi-calendar display
   - Etymology tracing to Primordial

**Complexity**: Medium
**Dependencies**: All previous phases
**Output**: Oracle tests, benchmarks, documentation, E2E tests

---

## 3. Data Models

### 3.1 Value Types (Immutable Structs)

#### CanonicalTick

```csharp
/// <summary>
/// Canonical simulation time - absolute, monotonic tick counter.
/// Starts at 0 (world genesis) and increments uniformly.
/// Storage format: long field named "tick" in JSON/ArangoDB.
/// </summary>
public readonly record struct CanonicalTick(long Value) : IComparable<CanonicalTick>
{
    public static readonly CanonicalTick Genesis = new(0);

    public CanonicalTick Next() => new(Value + 1);
    public CanonicalTick Add(long delta) => new(Value + delta);
    public CanonicalTick Subtract(long delta) => new(Value - delta);

    public int CompareTo(CanonicalTick other) => Value.CompareTo(other.Value);

    public static bool operator <(CanonicalTick a, CanonicalTick b) => a.Value < b.Value;
    public static bool operator >(CanonicalTick a, CanonicalTick b) => a.Value > b.Value;
    public static bool operator <=(CanonicalTick a, CanonicalTick b) => a.Value <= b.Value;
    public static bool operator >=(CanonicalTick a, CanonicalTick b) => a.Value >= b.Value;
    public static bool operator ==(CanonicalTick a, CanonicalTick b) => a.Value == b.Value;
    public static bool operator !=(CanonicalTick a, CanonicalTick b) => a.Value != b.Value;

    public override string ToString() => $"Tick {Value}";
}
```

#### CanonicalLength

```csharp
/// <summary>
/// Canonical spatial unit for distances, heights, radii.
/// Storage format: double field named "length", "distance", "radius", "elevation" in JSON/ArangoDB.
/// Real-world interpretation defined by per-world CanonicalScale.
/// </summary>
public readonly record struct CanonicalLength(double Value) : IComparable<CanonicalLength>
{
    public static readonly CanonicalLength Zero = new(0);

    public CanonicalLength Add(CanonicalLength other) => new(Value + other.Value);
    public CanonicalLength Subtract(CanonicalLength other) => new(Value - other.Value);
    public CanonicalLength Scale(double factor) => new(Value * factor);
    public CanonicalLength Abs() => new(Math.Abs(Value));

    public int CompareTo(CanonicalLength other) => Value.CompareTo(other.Value);

    public static bool operator <(CanonicalLength a, CanonicalLength b) => a.Value < b.Value;
    public static bool operator >(CanonicalLength a, CanonicalLength b) => a.Value > b.Value;
    public static bool operator <=(CanonicalLength a, CanonicalLength b) => a.Value <= b.Value;
    public static bool operator >=(CanonicalLength a, CanonicalLength b) => a.Value >= b.Value;

    public static CanonicalLength operator +(CanonicalLength a, CanonicalLength b) => a.Add(b);
    public static CanonicalLength operator -(CanonicalLength a, CanonicalLength b) => a.Subtract(b);
    public static CanonicalLength operator *(CanonicalLength a, double factor) => a.Scale(factor);
    public static CanonicalLength operator *(double factor, CanonicalLength a) => a.Scale(factor);
    public static CanonicalLength operator /(CanonicalLength a, double divisor) => a.Scale(1.0 / divisor);

    public override string ToString() => $"{Value} CLU";
}
```

#### CanonicalArea

```csharp
/// <summary>
/// Canonical area unit (derived from CanonicalLength²).
/// Storage format: double field named "area" in JSON/ArangoDB.
/// </summary>
public readonly record struct CanonicalArea(double Value) : IComparable<CanonicalArea>
{
    public static readonly CanonicalArea Zero = new(0);

    public static CanonicalArea FromSquare(CanonicalLength side)
        => new(side.Value * side.Value);

    public static CanonicalArea FromRectangle(CanonicalLength width, CanonicalLength height)
        => new(width.Value * height.Value);

    public CanonicalLength ToEquivalentSquareSide()
        => new(Math.Sqrt(Value));

    public CanonicalArea Add(CanonicalArea other) => new(Value + other.Value);
    public CanonicalArea Subtract(CanonicalArea other) => new(Value - other.Value);
    public CanonicalArea Scale(double factor) => new(Value * factor);

    public int CompareTo(CanonicalArea other) => Value.CompareTo(other.Value);

    public static CanonicalArea operator +(CanonicalArea a, CanonicalArea b) => a.Add(b);
    public static CanonicalArea operator -(CanonicalArea a, CanonicalArea b) => a.Subtract(b);
    public static CanonicalArea operator *(CanonicalArea a, double factor) => a.Scale(factor);

    public override string ToString() => $"{Value} CLU²";
}
```

#### CanonicalExtent

```csharp
/// <summary>
/// Bounding box in canonical coordinates.
/// Used for BruTile tile schema mapping.
/// </summary>
public readonly record struct CanonicalExtent(
    double MinX,
    double MinY,
    double MaxX,
    double MaxY)
{
    public double Width => MaxX - MinX;
    public double Height => MaxY - MinY;
    public CanonicalArea Area => new((MaxX - MinX) * (MaxY - MinY));

    public static readonly CanonicalExtent UnitSquare = new(0, 0, 1, 1);

    public static CanonicalExtent Centered(double radius) =>
        new(-radius, -radius, radius, radius);

    public bool Contains(double x, double y) =>
        x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;

    public override string ToString() =>
        $"[({MinX}, {MinY}) to ({MaxX}, {MaxY})]";
}
```

### 3.2 Configuration Models

#### CanonicalScale

```csharp
/// <summary>
/// Defines how canonical spatial units map to real-world measurements.
/// Stored in WorldMetadata.
/// </summary>
public record CanonicalScale
{
    /// <summary>
    /// Length of 1 CLU in meters.
    /// Example: 1000.0 = 1 CLU is 1 kilometer.
    /// </summary>
    public required double LengthInMeters { get; init; }

    /// <summary>
    /// World radius in canonical units.
    /// Example: 6371.0 for Earth-like world at 1 CLU = 1 km.
    /// </summary>
    public required CanonicalLength WorldRadius { get; init; }

    /// <summary>
    /// Surface gravity in m/s² (optional).
    /// Earth = 9.81 m/s².
    /// </summary>
    public double? GravityInMetersPerSecondSquared { get; init; }

    /// <summary>
    /// World surface area (optional, derived from radius if not specified).
    /// </summary>
    public CanonicalArea? SurfaceArea { get; init; }

    /// <summary>
    /// World extent for tile schema mapping.
    /// </summary>
    public required CanonicalExtent WorldExtent { get; init; }
}
```

#### CalendarDefinition

```csharp
/// <summary>
/// JSON-driven calendar definition for complex calendar systems.
/// </summary>
public record CalendarDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string? CultureId { get; init; }
    public required CanonicalTick OriginTick { get; init; }

    public required List<CalendarEra> Eras { get; init; }
    public List<CalendarCycle>? Cycles { get; init; }
    public LeapRules? LeapRules { get; init; }
    public EraOverflowBehavior OverflowBehavior { get; init; } = EraOverflowBehavior.ContinueCounting;
}

public record CalendarEra(
    string Name,
    CanonicalTick StartTick,
    bool ResetsYearCount
);

public record CalendarCycle(
    string Name,
    int Length,
    string Unit,
    bool NestedIn
);

public record LeapRules(
    int BaseYearLength,
    List<LeapRule> Rules
);

public record LeapRule(
    int Frequency,
    int Offset,
    int DaysAdded,
    string? Exception
);

public enum EraOverflowBehavior
{
    ContinueCounting,
    ResetToOne,
    NegativeYears
}
```

### 3.3 Primordial Language Models

#### PrimordialLexeme

```csharp
/// <summary>
/// A word in the Primordial Language - the "true name" of a concept.
/// Stored in ArangoDB primordial_lexemes collection.
/// </summary>
public record PrimordialLexeme
{
    public required string Id { get; init; }

    /// <summary>
    /// The true phonological form in Primordial.
    /// Example: "lîn" (with diacritics for long vowels).
    /// </summary>
    public required string TrueForm { get; init; }

    /// <summary>
    /// Semantic meaning (English gloss for reference).
    /// Example: "flowing water, river".
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Semantic field for categorization.
    /// </summary>
    public required SemanticField Field { get; init; }

    /// <summary>
    /// Tick when this concept was "named" (usually 0 for core vocabulary).
    /// </summary>
    public required CanonicalTick CreatedTick { get; init; }

    /// <summary>
    /// If this is a compound, lists component primordial lexeme IDs.
    /// Example: "kâr-lîn" (high-water) = ["prim_high_001", "prim_water_001"]
    /// </summary>
    public List<string>? CompoundOf { get; init; }
}
```

### 3.4 Entity Updates

#### TerrainFeature (Updated)

```csharp
public record TerrainFeature
{
    public required string Id { get; init; }
    public required TerrainType Type { get; init; }
    public required CanonicalTick FormedTick { get; init; }

    // Spatial properties (canonical units)
    public required Point2D<CanonicalLength> Position { get; init; }
    public required CanonicalLength Elevation { get; init; }

    /// <summary>
    /// Primordial "true name" assigned at formation.
    /// Generated before any culture exists.
    /// Example: "Kâroth-ûr" (Great Fire Mountain).
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Cultural names given by different peoples.
    /// Key = cultureId, Value = local name.
    /// Example: { "culture_elvish": "Orodruin" }
    /// </summary>
    public Dictionary<string, string> CulturalNames { get; init; } = new();
}
```

#### Species (Updated)

```csharp
public record Species
{
    public required string Id { get; init; }
    public required CanonicalTick EmergenceTick { get; init; }

    /// <summary>
    /// Primordial "true name" for this species.
    /// Example: "Eldar" (Star-people).
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Cultural names for this species.
    /// Key = cultureId, Value = local name.
    /// </summary>
    public Dictionary<string, string> CulturalNames { get; init; } = new();

    // ... other properties
}
```

### 3.5 Event Payloads

#### GenesisEventPayload

```csharp
public record GenesisEventPayload
{
    public required long Seed { get; init; }
    public required int PrimordialVocabularySize { get; init; }
    public required CanonicalScale CanonicalScale { get; init; }
    public required WorldParameters Parameters { get; init; }
}
```

#### TerrainFormedEventPayload

```csharp
public record TerrainFormedEventPayload
{
    public required TerrainType Type { get; init; }
    public required CanonicalLength Elevation { get; init; }
    public required string PrimordialName { get; init; }
    public required string Meaning { get; init; }
    public required Point2D<CanonicalLength> Position { get; init; }
}
```

#### FeatureNamedEventPayload

```csharp
public record FeatureNamedEventPayload
{
    public required string CultureId { get; init; }
    public required string CulturalName { get; init; }
    public required string DerivedFrom { get; init; }
    public required string LocalMeaning { get; init; }
}
```

#### CalendarCreatedEventPayload

```csharp
public record CalendarCreatedEventPayload
{
    public required string CalendarId { get; init; }
    public required string Name { get; init; }
    public required string? CultureId { get; init; }
    public required CanonicalTick OriginTick { get; init; }
    public required List<CalendarEra> Eras { get; init; }
}
```

---

## 4. Integration Points

### 4.1 Contracts Layer

**Project**: `project/contracts/SimWorld.Abstractions/`

**New Namespaces**:

- `SimWorld.Abstractions.Time` - Canonical time types
- `SimWorld.Abstractions.Space` - Canonical space types
- `SimWorld.Abstractions.Primordial` - Primordial language types

**Key Files**:

```
SimWorld.Abstractions/
├── Time/
│   ├── CanonicalTick.cs
│   ├── ICalendar.cs
│   ├── CalendarDefinition.cs
│   └── CalendarEra.cs
├── Space/
│   ├── CanonicalLength.cs
│   ├── CanonicalArea.cs
│   ├── CanonicalExtent.cs
│   ├── CanonicalScale.cs
│   └── CanonicalScaleExtensions.cs
└── Primordial/
    ├── PrimordialLexeme.cs
    ├── PrimordialPhonology.cs
    └── IPrimordialNameGenerator.cs
```

### 4.2 Plugin Implementations

**Project**: `project/plugins/SimWorld.Time/`

**Calendar System**:

```
SimWorld.Time/
├── Calendars/
│   ├── ElvishCalendar.cs
│   ├── DwarvenCalendar.cs
│   └── HumanCalendar.cs
├── CalendarInterpreter.cs
├── CalendarService.cs
└── TimePlugin.cs
```

**Project**: `project/plugins/SimWorld.Primordial/`

**Primordial System**:

```
SimWorld.Primordial/
├── PrimordialNameGenerator.cs
├── PrimordialVocabularyGenerator.cs
├── Services/
│   └── PrimordialService.cs
└── PrimordialPlugin.cs
```

### 4.3 Storage Layer

**Project**: `project/plugins/SimWorld.Storage.ArangoDB/`

**New Collections**:

- `calendars` - Document collection for calendar definitions
- `primordial_lexemes` - Document collection for Primordial vocabulary

**New Repositories**:

```
SimWorld.Storage.ArangoDB/
├── Repositories/
│   ├── ArangoCalendarRepository.cs
│   └── ArangoPrimordialLexemeRepository.cs
└── scripts/
    ├── init-calendars.aql
    └── init-primordial.aql
```

### 4.4 Event Sourcing Integration

**WorldEvent Updates**:

```csharp
// All events already have tick field (long)
// Add optional calendarReferences field

public record WorldEvent
{
    // Existing fields
    public required long Tick { get; init; }  // Canonical time

    // New optional field
    public Dictionary<string, string>? CalendarReferences { get; init; }
    // Example: { "calendar_elvish": "Year 167 of First Age" }
}
```

### 4.5 Build-World Bridge

**Project**: `project/plugins/SimWorld.Core/`

**Bridge Code**:

```csharp
public static class BuildWorldBridge
{
    /// <summary>
    /// Convert build-world double values to canonical length.
    /// Build-world coordinates are interpreted as canonical units.
    /// </summary>
    public static CanonicalLength ToCanonicalLength(double buildWorldValue)
        => new(buildWorldValue);

    public static CanonicalArea ToCanonicalArea(double buildWorldArea)
        => new(buildWorldArea);

    /// <summary>
    /// Convert HierarchicalVoronoiCell to sim-world RegionGeometry.
    /// All spatial values become canonical units.
    /// </summary>
    public static RegionGeometry ToRegionGeometry(
        HierarchicalVoronoiCell cell,
        string worldId)
    {
        return new RegionGeometry
        {
            RegionId = RegionId.Create(worldId, cell.HierarchicalId),
            Site = cell.Site,  // Point2D<double> → interpreted as canonical
            Vertices = cell.Vertices,  // List<Point2D<double>> → canonical
            Area = new CanonicalArea(ComputePolygonArea(cell.Vertices)),
            Level = cell.Level,
            ParentId = cell.ParentId != null
                ? RegionId.Create(worldId, cell.ParentId)
                : null
        };
    }
}
```

### 4.6 Domain Rules Update

**Example: Settlement Rules**

Before (no canonical units):

```csharp
public static class SettlementRules
{
    public const double MinTownSpacing = 10.0; // What unit? km? miles?
}
```

After (with canonical units):

```csharp
public static class SettlementRules
{
    /// <summary>
    /// Minimum distance between major settlements.
    /// At Earth scale (1 CLU = 1 km), this is 10 km.
    /// At regional scale (1 CLU = 100 m), this is 1 km.
    /// </summary>
    public static readonly CanonicalLength MinTownSpacing = new(10.0);
}
```

---

## 5. Testing Strategy

### 5.1 Unit Tests

**Project**: `project/tests/SimWorld.Tests.Unit/`

**Test Categories**:

1. **CanonicalTick Tests**

   - `CanonicalTickTests.cs`
   - Test arithmetic: Next(), Add(), Subtract()
   - Test comparison operators
   - Test Genesis constant
   - Test value equality

2. **CanonicalLength/Area Tests**

   - `CanonicalLengthTests.cs`
   - Test arithmetic: Add, Subtract, Scale
   - Test comparison operators
   - Test area derivation: FromSquare, FromRectangle
   - Test extent calculations

3. **CanonicalScale Tests**

   - `CanonicalScaleTests.cs`
   - Test ToMeters/FromMeters conversions
   - Test ToKilometers for display
   - Test round-trip accuracy
   - Test scale-dependent rules

4. **Calendar Tests**

   - `CalendarTests.cs`
   - Test date formatting (tick → string)
   - Test date parsing (string → tick)
   - Test null for tick before origin
   - Test era transitions
   - Test leap year handling

5. **Primordial Tests**
   - `PrimordialPhonologyTests.cs`
   - Test subset derivation
   - Test phoneme inventory consistency
   - `PrimordialNameGeneratorTests.cs`
   - Test deterministic generation
   - Test compound composition
   - Test semantic field mapping

### 5.2 Integration Tests

**Project**: `project/tests/SimWorld.Tests.Integration/`

**Test Scenarios**:

1. **Calendar Storage Tests**

   - `CalendarRepositoryTests.cs`
   - Test calendar CRUD operations
   - Test calendar retrieval by culture
   - Test multi-calendar coexistence

2. **Primordial Storage Tests**

   - `PrimordialLexemeRepositoryTests.cs`
   - Test Primordial lexeme CRUD
   - Test vocabulary generation
   - Test semantic field queries

3. **Etymology Integration Tests**

   - `EtymologyToPrimordialTests.cs`
   - Test cultural lexeme → Primordial traversal
   - Test cognate discovery via Primordial
   - Test edge creation and traversal

4. **Spatial Integration Tests**
   - `BuildWorldBridgeTests.cs`
   - Test Voronoi cell conversion
   - Test canonical unit consistency
   - Test domain rules with scale

### 5.3 Oracle Tests

**Project**: `project/tests/SimWorld.Tests.Oracle/`

**Canonical Test Data**:

1. **Calendar Oracle Tests**

   - `CalendarOracleTests.cs`
   - Canonical test data for known calendar conversions
   - Verify Elvish Calendar accuracy
   - Verify leap year calculations
   - Verify era transitions

2. **Etymology Oracle Tests**

   - `EtymologyOracleTests.cs`
   - Canonical etymology chains
   - Verify Primordial → Proto-Elvish → Modern Elvish
   - Verify cognate relationships

3. **Spatial Conversion Oracle Tests**
   - `SpatialConversionOracleTests.cs`
   - Canonical scale conversions
   - Earth-scale vs regional-scale accuracy
   - Import/export round-trip tests

### 5.4 Performance Benchmarks

**Project**: `project/tests/SimWorld.Tests.Benchmarks/`

**Benchmark Targets**:

| Operation           | Target | Measurement            |
| ------------------- | ------ | ---------------------- |
| Tick comparison     | < 10ns | Inline comparison      |
| Calendar format     | < 1ms  | Date string generation |
| Unit conversion     | < 1μs  | Arithmetic only        |
| Etymology query     | < 50ms | Graph traversal        |
| Primordial name gen | < 10ms | Composition            |

**BenchmarkDotNet Setup**:

```csharp
[MemoryDiagnoser]
public class CanonicalTimeBenchmarks
{
    [Benchmark]
    public bool TickComparison()
    {
        var tick1 = new CanonicalTick(1000000);
        var tick2 = new CanonicalTick(2000000);
        return tick1 < tick2;
    }

    [Benchmark]
    public string CalendarFormat()
    {
        var calendar = new ElvishCalendar();
        return calendar.FormatDate(new CanonicalTick(11000000));
    }

    [Benchmark]
    public double UnitConversion()
    {
        var length = new CanonicalLength(10.0);
        var scale = new CanonicalScale
        {
            LengthInMeters = 1000.0,
            WorldRadius = new CanonicalLength(6371.0),
            WorldExtent = CanonicalExtent.UnitSquare
        };
        return length.ToMeters(scale);
    }
}
```

### 5.5 End-to-End Tests

**Comprehensive Workflow Test**:

```csharp
[Fact]
public async Task CompleteSubstrate_WorkflowTest()
{
    // 1. World Genesis with canonical scale
    var genesisEvent = await CreateGenesisAsync(
        seed: 12345,
        primordialVocabSize: 500,
        scale: EarthScale()
    );
    Assert.Equal(0, genesisEvent.Tick);

    // 2. Generate Primordial vocabulary
    var primordialLexemes = await GeneratePrimordialVocabularyAsync(500);
    Assert.Equal(500, primordialLexemes.Count);
    Assert.All(primordialLexemes, lex => Assert.Equal(0, lex.CreatedTick.Value));

    // 3. Terrain formation with Primordial name (tick 500,000 - pre-cultural)
    var mountain = await FormMountainAsync(
        tick: 500000,
        elevation: new CanonicalLength(4.5),  // 4.5 km at Earth scale
        position: new Point2D<CanonicalLength>(100.0, 50.0)
    );
    Assert.Equal("Kâroth-ûr", mountain.PrimordialName);
    Assert.Empty(mountain.CulturalNames);  // No cultures yet

    // 4. Culture emergence and calendar creation (tick 10,500,000)
    var elvishCalendar = await CreateElvishCalendarAsync(
        originTick: 10500000
    );
    Assert.Equal(10500000, elvishCalendar.OriginTick.Value);

    // 5. Cultural naming of mountain (tick 11,000,000)
    var featureNamed = await NameFeatureAsync(
        featureId: mountain.Id,
        cultureId: "culture_elvish",
        name: "Orodruin",
        tick: 11000000
    );

    // 6. Verify calendar formatting
    var calendarDate = elvishCalendar.FormatDate(new CanonicalTick(11000000));
    Assert.Equal("Year 167 of the First Age", calendarDate);

    // 7. Proto-Elvish derives from Primordial
    var protoElvish = await CreateProtoElvishAsync(tick: 10500000);
    var lexemeLin = await CreateLexemeAsync(
        languageId: protoElvish.Id,
        form: "lina",
        primordialRoot: "prim_water_001",  // "lîn"
        tick: 10500000
    );

    // 8. Query etymology to Primordial
    var etymology = await _etymologyService.GetEtymologyChainAsync(lexemeLin.Id);
    var primordialNode = etymology.Last();
    Assert.True(primordialNode.IsPrimordial);
    Assert.Equal("lîn", primordialNode.Form);

    // 9. Verify spatial consistency
    var mountainHeightMeters = mountain.Elevation.ToMeters(_worldScale);
    Assert.Equal(4500.0, mountainHeightMeters, precision: 0.01);

    // 10. Verify multi-system integration
    Assert.True(mountain.CulturalNames.ContainsKey("culture_elvish"));
    Assert.Equal("Orodruin", mountain.CulturalNames["culture_elvish"]);
}
```

---

## 6. Migration Strategy

### 6.1 Phase 1: Additive Only (No Breaking Changes)

**Week 1-2**: Implement substrate types without touching existing code

- Add CanonicalTick, CanonicalLength, CanonicalArea types
- Add ICalendar interface
- Add PrimordialLexeme model
- No changes to existing domain systems yet

### 6.2 Phase 2: Parallel Implementation

**Week 3-4**: Run new and old systems in parallel

- WorldEvent still has `tick` field (long)
- Add optional `canonicalTick` computed property
- Allow both raw doubles and CanonicalLength in APIs
- Verify consistency between old and new

### 6.3 Phase 3: Gradual Migration

**Week 5-6**: Migrate domain systems one at a time

- Update Settlement system to use CanonicalLength
- Update Geology system to use CanonicalLength
- Update Language system to connect to Primordial
- Each system migration is independent

### 6.4 Phase 4: Deprecation

**Week 7-8**: Remove old code

- Remove raw `double` spatial APIs
- Make CanonicalLength/Area required everywhere
- Update all event payloads
- Final verification and cleanup

---

## 7. Performance Considerations

### 7.1 Value Type Optimization

**Stack Allocation**: CanonicalTick, CanonicalLength, CanonicalArea are structs

- No heap allocations for substrate types
- No GC pressure
- Cache-friendly

**Inlining**: Comparison and arithmetic operators are simple

- JIT will inline most operations
- Near-zero overhead compared to raw long/double

### 7.2 Calendar Caching

**Problem**: Calendar date formatting can be expensive for complex calendars

**Solution**: LRU cache for recent conversions

```csharp
public class CachedCalendar : ICalendar
{
    private readonly ICalendar _inner;
    private readonly LRUCache<CanonicalTick, string> _cache;

    public string? FormatDate(CanonicalTick tick)
    {
        if (_cache.TryGet(tick, out var cached))
            return cached;

        var formatted = _inner.FormatDate(tick);
        _cache.Add(tick, formatted);
        return formatted;
    }
}
```

### 7.3 Primordial Name Generation

**Problem**: Name generation involves dictionary lookups and string composition

**Solution**: Deterministic seed-based generation + memoization

```csharp
public class MemoizedPrimordialNameGenerator : IPrimordialNameGenerator
{
    private readonly Dictionary<(SemanticField, string), string> _cache = new();

    public string GenerateTrueName(SemanticField field, params string[] modifiers)
    {
        var key = (field, string.Join("-", modifiers));
        if (_cache.TryGetValue(key, out var cached))
            return cached;

        var generated = GenerateInternal(field, modifiers);
        _cache[key] = generated;
        return generated;
    }
}
```

### 7.4 Etymology Query Optimization

**Problem**: Deep etymology chains (20+ generations) can be slow

**Solution**: Use ArangoDB BFS traversal with depth limit

```aql
FOR ancestor, edge, path IN 1..50 OUTBOUND @lexemeId lexeme_derives_from
    OPTIONS { uniqueVertices: "global", bfs: true }
    LIMIT 100  // Safety limit
    RETURN {
        form: ancestor.abstractPhonology,
        language: DOCUMENT("languages", ancestor.languageId).name,
        isPrimordial: ancestor.languageId == "primordial",
        depth: LENGTH(path.edges)
    }
```

---

## 8. Open Questions & Risks

### 8.1 Open Questions

1. **Q**: Should CanonicalTick support negative values for "before genesis" scenarios?

   - **Options**: A) No negatives (tick 0 is absolute start), B) Allow negatives (theoretical)
   - **Recommendation**: No negatives - tick 0 is absolute genesis

2. **Q**: Should calendar definitions be versioned (v1, v2)?

   - **Impact**: Calendars might evolve (reform events)
   - **Recommendation**: Yes - calendar definitions should be immutable, create new version for reforms

3. **Q**: Should Primordial phonology be configurable per-world or fixed?

   - **Options**: A) Fixed (all worlds share), B) Configurable (each world can customize)
   - **Recommendation**: Fixed for Phase 1 (simplicity), configurable in Phase 2 if needed

4. **Q**: Should CanonicalExtent be mutable or immutable?
   - **Impact**: World extent might grow as regions are discovered
   - **Recommendation**: Immutable - set once at genesis, large enough to accommodate all future regions

### 8.2 Risks

| Risk                      | Impact                                      | Probability | Mitigation                                             |
| ------------------------- | ------------------------------------------- | ----------- | ------------------------------------------------------ |
| **Performance**           | Substrate types used everywhere             | Low         | Value types are stack-allocated, near-zero overhead    |
| **Migration**             | Breaking changes to existing code           | Medium      | Gradual migration, parallel implementation             |
| **Calendar Complexity**   | Complex calendars (Mayan) hard to implement | Medium      | Hybrid approach: simple=JSON, complex=code             |
| **Etymology Performance** | Deep chains slow to traverse                | Low         | BFS traversal, depth limit, caching                    |
| **Primordial Coverage**   | 500 lexemes not enough                      | Medium      | Expandable - can add more roots later                  |
| **Scale Confusion**       | Developers forget to use scale              | Medium      | Type safety (CanonicalLength), documentation, examples |

---

## 9. Success Metrics

### 9.1 Functional Metrics

- [ ] All WorldEvent records use CanonicalTick (long field)
- [ ] All spatial entities use CanonicalLength/Area
- [ ] 3+ calendar implementations (Elvish, Dwarven, Human)
- [ ] 500+ Primordial lexemes generated at genesis
- [ ] Etymology queries traverse to Primordial
- [ ] All domain rules use canonical units

### 9.2 Performance Metrics

- [ ] Tick comparison: < 10ns
- [ ] Calendar formatting: < 1ms
- [ ] Unit conversion: < 1μs
- [ ] Etymology query (20 gens): < 50ms
- [ ] Primordial name generation: < 10ms
- [ ] No measurable performance regression vs raw long/double

### 9.3 Code Quality Metrics

- [ ] 90%+ unit test coverage for substrate types
- [ ] 100% integration test coverage for critical paths
- [ ] Zero compiler warnings
- [ ] All public APIs have XML documentation
- [ ] Oracle tests pass with 100% accuracy

---

## 10. Next Steps

### Immediate Actions

1. **Review Plan**: Get stakeholder approval on technical approach
2. **Create Task List**: Break down into actionable tasks (`/speckit.tasks`)
3. **Set Up Project Structure**: Create Time, Space, Primordial subdirectories in SimWorld.Abstractions
4. **Phase 1 Kickoff**: Begin CanonicalTick implementation

### Phase 1 Deliverables (Week 1)

- [ ] CanonicalTick value type
- [ ] CanonicalLength value type
- [ ] CanonicalArea value type
- [ ] CanonicalExtent value type
- [ ] CanonicalScale model
- [ ] ICalendar interface
- [ ] PrimordialLexeme model
- [ ] All unit tests pass

---

**Plan Status**: Ready for task breakdown
**Next Command**: `/speckit.tasks` to create actionable task list
