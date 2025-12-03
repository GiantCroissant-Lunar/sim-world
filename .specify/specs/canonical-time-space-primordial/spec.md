# Specification: Canonical Time, Space & Primordial Language

**Feature Name**: Canonical Time, Space & Primordial Language
**RFC Reference**: `docs/rfcs/004-canonical-time-primordial-language.md`
**Created**: 2025-12-02
**Status**: Draft

---

## 1. Feature Overview

### What is being built?

Three foundational substrate systems that separate **simulation reality** from **cultural constructs**:

1. **Canonical Time System** - Absolute, monotonic tick counter with calendar projections
2. **Canonical Space System** - Unified spatial units (length/area) with per-world scale mappings
3. **Primordial Language System** - Meta-language existing from world genesis, source of all "true names"

### Why is it needed?

**Problem 1: Time Representation**

- Without canonical time, events are tied to cultural calendars
- Can't represent pre-cultural geological events consistently
- Multiple calendars create confusion about "when" things happened
- Event replay and causality tracking need absolute ordering

**Problem 2: Spatial Consistency**

- Without canonical space, every distance/area is arbitrary
- Can't meaningfully import real-world data (no scale reference)
- Domain rules (erosion, settlement spacing) can't be transferred between worlds
- No consistent way to reason about "how far" or "how big"

**Problem 3: Pre-Cultural Naming**

- Mountains, rivers, species form before any culture exists
- Need consistent names for entities across cultural boundaries
- Etymology tracking requires common root for all languages
- No way to represent "true names" in lore/magic systems

### Who will use it?

**Canonical Time:**

- **Simulation Engine**: Orders all events by tick
- **Domain Systems**: Index entities by creation tick
- **Calendar Systems**: Project ticks to cultural dates
- **Players/UI**: See events in both canonical and cultural time

**Canonical Space:**

- **All Domain Layers**: Use canonical units for distances, areas, heights
- **Build-World Integration**: Voronoi cells, grid overlays use canonical coordinates
- **Import/Export**: Real-world data mapped via per-world scale
- **Players/UI**: See distances in cultural measurement systems (miles, leagues, etc.)

**Primordial Language:**

- **Language Evolution System**: All words derive from Primordial roots
- **Terrain Generation**: Features assigned "true names" at formation
- **Species System**: Species receive Primordial names at emergence
- **Players/UI**: Explore etymology, discover "true names"

---

## 2. Requirements

### 2.1 Functional Requirements: Canonical Time

#### FR-TIME-1: Monotonic Tick Counter

- **MUST** maintain a strictly increasing tick counter starting from 0
- **MUST** ensure ticks are sequential with no gaps or duplicates
- **MUST** support tick values up to Int64 range (9 quintillion+)
- **MUST** represent tick as `long` in storage and wire formats
- **MUST** provide `CanonicalTick` value type with comparison operators

#### FR-TIME-2: Genesis Tick

- **MUST** define Tick 0 as "World Genesis"
- **MUST** allow pre-cultural events (geology, species) to use low tick values
- **MUST** ensure no events can have negative ticks

#### FR-TIME-3: Tick Semantics

- **MUST** keep tick semantics flexible (1 tick could represent 1000 years, 1 year, 1 day)
- **MUST NOT** hardcode real-time duration into tick type
- **SHOULD** document recommended tick rates per simulation scale (geological, cultural, detailed)

#### FR-TIME-4: Calendar Projection

- **MUST** support multiple calendars coexisting at same tick
- **MUST** allow calendars to be created after genesis (calendars have originTick)
- **MUST** support calendar formatting (tick → cultural date string)
- **MUST** support calendar parsing (cultural date string → tick)
- **MUST** return null for dates before calendar origin
- **MUST** associate calendars with owning culture (nullable for "universal" calendars)

#### FR-TIME-5: Calendar Eras

- **MUST** support named eras with start ticks
- **MUST** support era year reset behavior (year 1 of Second Age)
- **MUST** support continuous year counting across eras
- **SHOULD** support negative years (events before era officially starts)

#### FR-TIME-6: Complex Calendar Systems

- **MUST** support cyclical periods (Mayan b'ak'tun, Chinese 60-year cycle)
- **MUST** support leap rules (leap years, intercalation)
- **MUST** support exception rules (Gregorian "except centuries not divisible by 400")
- **SHOULD** define calendar systems via JSON schema (declarative)

#### FR-TIME-7: Event Storage

- **MUST** store all WorldEvent records with canonical tick
- **MAY** optionally store calendar references in event payload
- **MUST** ensure hash chain uses canonical tick, not calendar dates

### 2.2 Functional Requirements: Canonical Space

#### FR-SPACE-1: Canonical Length Type

- **MUST** define `CanonicalLength` value type with double precision
- **MUST** provide arithmetic operators (+, -, \*, comparison)
- **MUST** represent length as `double` field (`length`, `radius`, `distance`, `elevation`) in storage
- **MUST** ensure all simulation-internal distances use CanonicalLength

#### FR-SPACE-2: Canonical Area Type

- **MUST** define `CanonicalArea` derived from CanonicalLength²
- **MUST** provide factory methods: FromSquare, FromRectangle
- **MUST** provide conversion to equivalent square side length
- **MUST** represent area as `double` field in storage

#### FR-SPACE-3: Per-World Scale Mapping

- **MUST** define `CanonicalScale` record per world
- **MUST** specify lengthInMeters (how many meters = 1 CLU)
- **MUST** specify worldRadius in canonical units
- **MAY** specify gravity in m/s² (optional, for physics)
- **MAY** specify surface area (optional, derived from radius if not provided)

#### FR-SPACE-4: Scale Conversion Utilities

- **MUST** provide ToMeters(CanonicalLength, CanonicalScale)
- **MUST** provide FromMeters(double meters, CanonicalScale)
- **MUST** provide ToSquareMeters, ToSquareKilometers for areas
- **MUST** provide ToKilometers for display convenience

#### FR-SPACE-5: Canonical Extent (Bounding Box)

- **MUST** define `CanonicalExtent` with MinX, MinY, MaxX, MaxY
- **MUST** provide Width and Height properties
- **MUST** support UnitSquare preset (0,0 to 1,1)
- **MUST** support Centered(radius) preset (-R,-R to R,R)
- **MUST** use extent for BruTile tile schema mapping

#### FR-SPACE-6: Build-World Integration

- **MUST** interpret all build-world coordinates as canonical units
- **MUST** map Voronoi cell positions to CanonicalLength
- **MUST** map cell areas to CanonicalArea
- **MUST** map grid overlay cells to canonical coordinates

#### FR-SPACE-7: Domain Rules Using Canonical Units

- **MUST** define all settlement spacing rules in canonical units
- **MUST** define all erosion cell sizes in canonical units
- **MUST** define all elevation constraints in canonical units
- **MUST** ensure rules are transferable between worlds (same canonical values)

#### FR-SPACE-8: Import/Export Real-World Data

- **MUST** support importing elevation data (meters) via scale
- **MUST** support importing distances (km) via scale
- **MUST** support importing areas (km²) via scale
- **MUST** provide RealWorldImporter utility class

#### FR-SPACE-9: Tile Schema Mapping

- **MUST** support custom tile schema for BruTile
- **MUST** map canonical extent to tile XYZ indices
- **MUST** use custom SRS (SIMWORLD:1), not Earth projections
- **MUST** avoid unnecessary spherical projection math

### 2.3 Functional Requirements: Primordial Language

#### FR-PRIM-1: Primordial Lexeme Storage

- **MUST** store PrimordialLexeme in `primordial_lexemes` collection
- **MUST** include fields: id, trueForm, meaning, semanticField, createdTick
- **MUST** support compound primordial roots (compoundOf field)
- **MUST** create primordial vocabulary at tick 0 (or treat as eternal)

#### FR-PRIM-2: Primordial Phonology

- **MUST** define consistent phoneme inventory for Primordial
- **MUST** include 24 consonants (typologically plausible)
- **MUST** include 10 vowels (5 short + 5 long with diacritics)
- **MUST** include 6 diphthongs (common falling diphthongs)
- **MUST NOT** be "all possible sounds" - must be internally consistent
- **MUST** be articulable by humanoid vocal tracts

#### FR-PRIM-3: Cultural Language Derivation

- **MUST** allow cultural languages to derive from Primordial subsets
- **MUST** support phoneme subset selection based on complexity
- **MUST** track etymology edges from cultural lexemes to Primordial roots
- **MUST** support "imperfect hearing" (sound shifts from Primordial)

#### FR-PRIM-4: True Names for Entities

- **MUST** assign Primordial "true name" to terrain features at formation
- **MUST** assign Primordial "true name" to species at emergence
- **MUST** store primordialName field on entities
- **MUST** generate true names before any culture exists

#### FR-PRIM-5: Primordial Name Generation

- **MUST** provide IPrimordialNameGenerator interface
- **MUST** support GenerateTrueName(SemanticField, modifiers)
- **MUST** support GenerateTerrainName(TerrainFeature)
- **MUST** support GenerateSpeciesName(Species)
- **MUST** compose names from Primordial root lexemes

#### FR-PRIM-6: Cultural Naming

- **MUST** allow cultures to assign local names to entities
- **MUST** store culturalNames as dictionary (cultureId → name)
- **MUST** track derivation from Primordial (how name was "heard")
- **MUST** support FeatureNamed event when culture names entity

#### FR-PRIM-7: Etymology to Primordial Root

- **MUST** support graph traversal from cultural lexeme to Primordial root
- **MUST** use `lexeme_derives_from` edges for etymology
- **MUST** flag Primordial lexemes (languageId = "primordial")
- **MUST** support AQL queries for full etymology chain

### 2.4 Non-Functional Requirements

#### NFR1: Performance

- **MUST** convert tick to calendar date in < 1ms
- **MUST** convert canonical units to real-world units in < 1μs (inline math)
- **MUST** generate Primordial name in < 10ms
- **SHOULD** cache frequently accessed calendar conversions

#### NFR2: Storage Efficiency

- **MUST** store tick as `long` (8 bytes) not string
- **MUST** store length/area as `double` (8 bytes) not string
- **MUST** use compact primordial lexeme representation

#### NFR3: Determinism

- **MUST** generate same Primordial names given same seed
- **MUST** generate same calendar dates given same tick
- **MUST** generate same canonical conversions given same scale

#### NFR4: Backwards Compatibility

- **MUST** support adding new calendars without schema migration
- **MUST** support adding new Primordial lexemes without breaking existing etymology
- **SHOULD** version calendar definitions for evolution

#### NFR5: Extensibility

- **MUST** support custom calendar implementations via ICalendar interface
- **MUST** support custom Primordial name generators
- **SHOULD** support plugin-based calendar systems

#### NFR6: Testability

- **MUST** provide test data for canonical scale scenarios (Earth-like, regional, coarse)
- **MUST** provide oracle tests for calendar conversion accuracy
- **MUST** provide oracle tests for etymology chains to Primordial

---

## 3. User Stories

### 3.1 Canonical Time Stories

#### US-TIME-1: Event Ordering

**As a** simulation engine
**I want** to order all events by canonical tick
**So that** event causality and replay are deterministic

**Acceptance Criteria:**

- [ ] All WorldEvent records have tick field (long)
- [ ] Events can be sorted by tick for replay
- [ ] Tick 0 represents world genesis
- [ ] Ticks are strictly increasing (no gaps, no duplicates)

#### US-TIME-2: Pre-Cultural Events

**As a** geology system
**I want** to record mountain formation events before any culture exists
**So that** geological history is independent of cultural timekeeping

**Acceptance Criteria:**

- [ ] Can create events at tick 500,000 (pre-cultural)
- [ ] Events have no calendar references (cultures don't exist yet)
- [ ] Primordial names assigned to features at formation
- [ ] Events are replayable to reconstruct pre-cultural world

#### US-TIME-3: Calendar Creation

**As a** culture system
**I want** to create a cultural calendar at a specific tick
**So that** cultures can track time in meaningful periods

**Acceptance Criteria:**

- [ ] Can create ElvishCalendar with originTick = 10,500,000
- [ ] Calendar has owning cultureId
- [ ] Calendar defines eras with start ticks
- [ ] Calendar supports year reset at era boundaries

#### US-TIME-4: Multiple Calendar Coexistence

**As a** world simulation
**I want** multiple calendars to be active at the same tick
**So that** different cultures have different timekeeping systems

**Acceptance Criteria:**

- [ ] At tick 15,000,000:
  - [ ] Elvish Calendar: "Year 1500 of the Second Age"
  - [ ] Dwarven Calendar: "Year of the Iron Crown, 847"
  - [ ] Human Calendar: "1247 After Founding"
- [ ] All calendars format same tick differently
- [ ] Calendar formatting returns null if tick < originTick

#### US-TIME-5: Calendar Date Display

**As a** player
**I want** to see events displayed in my culture's calendar
**So that** historical events make sense in my cultural context

**Acceptance Criteria:**

- [ ] Can format tick to calendar date string
- [ ] UI can display event in multiple calendars side-by-side
- [ ] Can choose "preferred calendar" for display
- [ ] Ancient events show "Before [Calendar] Era" if tick < originTick

### 3.2 Canonical Space Stories

#### US-SPACE-1: World Scale Definition

**As a** world builder
**I want** to define how canonical units map to real-world measurements
**So that** the world has consistent scale and I can import real data

**Acceptance Criteria:**

- [ ] Can define CanonicalScale with lengthInMeters = 1000.0 (Earth-like, 1 CLU = 1 km)
- [ ] Can define worldRadius = 6371.0 CLU (Earth-sized)
- [ ] Scale stored in world metadata
- [ ] All domain systems use this scale for conversions

#### US-SPACE-2: Canonical Unit Usage

**As a** settlement system
**I want** to define minimum town spacing as 10 CLU
**So that** the rule applies consistently regardless of world scale

**Acceptance Criteria:**

- [ ] Rule: MinTownSpacing = CanonicalLength(10.0)
- [ ] At Earth scale (1 CLU = 1 km): towns 10 km apart
- [ ] At regional scale (1 CLU = 100 m): towns 1 km apart
- [ ] Rule is same canonical value, different real-world distance per scale

#### US-SPACE-3: Import Real-World Elevation

**As a** terrain system
**I want** to import real-world elevation data (meters)
**So that** I can use Earth DEM files for world generation

**Acceptance Criteria:**

- [ ] Can import Mt. Everest height: 8,848 meters
- [ ] Converts to canonical: FromMeters(8848, scale)
- [ ] At Earth scale (1 CLU = 1 km): 8.848 CLU
- [ ] At regional scale (1 CLU = 100 m): 88.48 CLU
- [ ] Stored as canonical, displayed as meters

#### US-SPACE-4: Build-World Integration

**As a** Voronoi generation system
**I want** all cell coordinates and areas to be canonical units
**So that** regions have consistent scale with rest of simulation

**Acceptance Criteria:**

- [ ] Voronoi cell position (X, Y) are canonical coordinates
- [ ] Cell area is CanonicalArea (CLU²)
- [ ] Cell edges have CanonicalLength
- [ ] Grid overlay cells use canonical coordinates
- [ ] Bridge code converts build-world double → CanonicalLength

#### US-SPACE-5: Tile Map Generation

**As a** map rendering system
**I want** to generate tiles over the fantasy world
**So that** players can zoom/pan the map

**Acceptance Criteria:**

- [ ] CanonicalExtent defines world bounding box
- [ ] BruTile schema maps canonical coords to XYZ tile indices
- [ ] Custom SRS "SIMWORLD:1" avoids Earth projection math
- [ ] Tiles generated at multiple zoom levels (0-10)

#### US-SPACE-6: Distance Display

**As a** player
**I want** to see distances in familiar units (km, miles, leagues)
**So that** spatial relationships are understandable

**Acceptance Criteria:**

- [ ] Can display CanonicalLength(10.0) as "10 km" (Earth scale)
- [ ] Can display CanonicalArea(100.0) as "100 km²" (Earth scale)
- [ ] UI can switch between metric/imperial
- [ ] Cultural measurement systems (leagues, furlongs) supported

### 3.3 Primordial Language Stories

#### US-PRIM-1: Primordial Vocabulary Generation

**As a** world generator
**I want** to create 500 Primordial lexemes at genesis
**So that** all future words have etymological roots

**Acceptance Criteria:**

- [ ] Genesis event includes primordialVocabularySize: 500
- [ ] 500 PrimordialLexeme records created at tick 0
- [ ] Lexemes cover all semantic fields (WATER, EARTH, FIRE, etc.)
- [ ] Lexemes use Primordial phonology (24 consonants, 10 vowels)

#### US-PRIM-2: Mountain True Name

**As a** terrain formation system
**I want** to assign a Primordial "true name" to newly formed mountains
**So that** the mountain has a name before any culture discovers it

**Acceptance Criteria:**

- [ ] TerrainFormed event at tick 500,000 (pre-cultural)
- [ ] Mountain receives primordialName: "Kâroth-ûr" (Great Fire Mountain)
- [ ] Name composed from Primordial roots: "kâr" (high) + "ûr" (fire)
- [ ] Name stored on TerrainFeature entity
- [ ] Name is deterministic (same seed → same name)

#### US-PRIM-3: Cultural Naming Discovery

**As a** culture system
**I want** cultures to assign local names when they discover terrain features
**So that** cultures have their own names derived from Primordial

**Acceptance Criteria:**

- [ ] FeatureNamed event at tick 11,000,000 (culture exists)
- [ ] Elvish culture names "Kâroth-ûr" as "Orodruin" (Mountain of Fire)
- [ ] Derivation tracked: Kâroth-ûr → Elvish phonology → Orodruin
- [ ] Multiple cultures can name same feature differently
- [ ] Cultural names stored in culturalNames dictionary

#### US-PRIM-4: Language Derivation from Primordial

**As a** language evolution system
**I want** Proto-Elvish to derive from Primordial
**So that** Elvish words have traceable etymology to "true forms"

**Acceptance Criteria:**

- [ ] Proto-Elvish created at tick 10,500,000
- [ ] Proto-Elvish phoneme inventory is subset of Primordial (18 consonants, 8 vowels)
- [ ] Proto-Elvish lexeme "lina" (river) derives from Primordial "lîn"
- [ ] Etymology edge: lina -[derives_from]-> lîn
- [ ] Sound changes tracked: lîn → lina (initial borrowing, vowel change)

#### US-PRIM-5: Etymology Query to True Form

**As a** player
**I want** to trace a Modern Elvish word back to its Primordial root
**So that** I understand the "true name" and full linguistic history

**Acceptance Criteria:**

- [ ] Can query etymology chain for "linvaar" (modern Elvish)
- [ ] Returns: linvaar → lin → lina → lîn (Primordial)
- [ ] Final node flagged as isPrimordial: true
- [ ] Query shows sound changes at each step
- [ ] Query completes in < 50ms

#### US-PRIM-6: Cognate Discovery via Primordial

**As a** linguist player
**I want** to find cognates across different language families
**So that** I can see how different cultures "heard" the same Primordial root

**Acceptance Criteria:**

- [ ] Can query descendants of Primordial "lîn" (water)
- [ ] Returns:
  - [ ] Elvish: "lin"
  - [ ] Dwarven: "lun"
  - [ ] Human: "lynn"
- [ ] All cognates trace to same Primordial root
- [ ] Sound changes show divergence paths

---

## 4. Success Criteria

### 4.1 Canonical Time

- [ ] All WorldEvent records have canonical tick field
- [ ] Can create events at tick 0 through 2^63-1 (long max)
- [ ] Can create multiple calendars per world
- [ ] Can format tick to calendar date string in < 1ms
- [ ] Can parse calendar date string to tick
- [ ] Calendar returns null for dates before originTick
- [ ] Multiple calendars coexist at same tick with different outputs
- [ ] Event replay uses canonical ticks, not calendar dates

### 4.2 Canonical Space

- [ ] All simulation distances use CanonicalLength type
- [ ] All simulation areas use CanonicalArea type
- [ ] World metadata includes CanonicalScale definition
- [ ] Can convert canonical to meters/kilometers
- [ ] Can convert meters/kilometers to canonical
- [ ] Can import real-world elevation/distance data
- [ ] Build-world coordinates map to canonical units
- [ ] Tile schema maps canonical extent to tile XYZ
- [ ] Domain rules use canonical units (settlement spacing, erosion cells, etc.)
- [ ] Per-world scale determines real-world interpretation

### 4.3 Primordial Language

- [ ] 500 Primordial lexemes created at world genesis
- [ ] Primordial phonology is typologically consistent
- [ ] All terrain features receive Primordial true names at formation
- [ ] All species receive Primordial true names at emergence
- [ ] Cultural languages derive phoneme subsets from Primordial
- [ ] Cultural lexemes have etymology edges to Primordial roots
- [ ] Can query full etymology chain to Primordial
- [ ] Can find cognates via shared Primordial ancestor
- [ ] Primordial name generation is deterministic (same seed → same names)

### 4.4 Integration

- [ ] All three systems work together seamlessly
- [ ] Pre-cultural events (tick < 10M) use canonical time and Primordial names
- [ ] Cultural events (tick > 10M) use calendars and derived languages
- [ ] Spatial features use canonical units with scale-appropriate display
- [ ] Etymology traces through time (tick) and language evolution

---

## 5. Out of Scope

### 5.1 Canonical Time - Out of Scope

#### Time Dilation / Relativity

- **NOT** implementing relativistic time effects
- **NOT** supporting multiple time flows for different regions
- **REASON**: Sim-world is not a physics simulation; one universal tick is sufficient

#### Calendar UI

- **NOT** implementing visual calendar widgets/pickers
- **NOT** implementing calendar localization (translations)
- **REASON**: UI concerns are separate from simulation substrate

#### Historical Calendar Research

- **NOT** implementing real-world historical calendars (Julian, Islamic, Chinese)
- **NOT** attempting archaeological accuracy
- **REASON**: Sim-world creates fictional calendars; real-world calendars are reference only

#### Timezones

- **NOT** implementing timezones or longitude-based time offsets
- **REASON**: Tick is global; local time variations are cultural display choices, not simulation mechanics

### 5.2 Canonical Space - Out of Scope

#### 3D Volumetric Space

- **NOT** implementing full 3D volumetric simulation (yet)
- **NOT** tracking underground volumes or atmospheric layers
- **REASON**: Phase 1 focuses on surface 2D + elevation; 3D volume for Phase 2

#### Spherical Coordinate Systems

- **NOT** implementing lat/lon coordinate system
- **NOT** implementing spherical distance calculations (great circles)
- **REASON**: Sim-world uses flat canonical coordinate space; sphere curvature is abstracted

#### Cultural Measurement Systems

- **NOT** implementing ancient measurement units (cubits, stadia, rods)
- **NOT** implementing imperial units beyond basic display
- **REASON**: Focus is on canonical substrate; cultural units are display-only later

#### Geodetic Datums

- **NOT** implementing WGS84, EPSG codes, or Earth-specific projections
- **REASON**: Sim-world uses custom SIMWORLD:1 SRS for fantasy maps

### 5.3 Primordial Language - Out of Scope

#### Primordial Grammar

- **NOT** implementing Primordial syntax or grammar rules
- **NOT** implementing Primordial sentence construction
- **REASON**: Primordial provides lexemes (words), not full linguistic system

#### Primordial Semantics

- **NOT** implementing meaning composition or semantic relationships
- **NOT** implementing synonyms, antonyms, or polysemy in Primordial
- **REASON**: Primordial is a lexicon for etymology, not a full semantic network

#### Primordial Script

- **NOT** implementing a writing system for Primordial
- **NOT** implementing glyphs or orthography for Primordial
- **REASON**: Primordial is phonological/semantic only; writing systems are cultural

#### Divine Speech Mechanics

- **NOT** implementing gameplay mechanics for speaking Primordial
- **NOT** implementing "true name power" magic system
- **REASON**: Magic system is separate RFC; Primordial provides foundation only

#### Primordial Morphology

- **NOT** implementing word formation rules (derivation, compounding) in Primordial
- **REASON**: Primordial lexemes are roots; morphology happens in cultural languages

### 5.4 General - Out of Scope

#### Real-Time Simulation

- **NOT** implementing real-time progression (ticks don't advance automatically)
- **REASON**: Sim-world is event-driven, not real-time; tick advancement is explicit

#### Network Synchronization

- **NOT** implementing multiplayer time synchronization
- **REASON**: Sim-world is single-player simulation, not multiplayer game

#### Historical Data Migration

- **NOT** implementing migration from non-canonical time/space systems
- **REASON**: This is foundational RFC; no legacy data exists yet

---

## 6. Integration Points

### 6.1 Depends On

- **RFC-001**: World architecture and event sourcing
- **RFC-002**: Hash chain and event store (tick field in WorldEvent)

### 6.2 Provides For

- **RFC-003**: Language evolution (Primordial roots, calendar display)
- **RFC-005**: Traceable geology (canonical elevation, Primordial mountain names)
- **RFC-008**: Spatial model (canonical coordinates for regions)
- **RFC-009**: Culture system (calendar creation, cultural naming)
- **RFC-010**: Settlement system (canonical spacing rules, settlement names)

### 6.3 Schema Updates

**New Schemas:**

- `canonical-scale.schema.json` - Per-world scale mapping
- `calendar-definition.schema.json` - Calendar system definition
- `primordial-lexeme.schema.json` - Primordial vocabulary

**Updated Schemas:**

- `world-metadata.schema.json` - Add canonicalScale field
- `world-event.schema.json` - Add calendarReferences field (optional)

**New Collections:**

- `primordial_lexemes` - Document collection for Primordial vocabulary
- `calendars` - Document collection for cultural calendars

**Updated Collections:**

- All spatial entities: position fields become canonical coordinates
- All temporal entities: use `tick` field for ordering

---

## 7. Examples

### 7.1 Example 1: Pre-Cultural World

**Tick 0 - Genesis:**

```json
{
  "eventType": "Genesis",
  "tick": 0,
  "payload": {
    "primordialVocabularySize": 500,
    "canonicalScale": {
      "lengthInMeters": 1000.0,
      "worldRadius": 6371.0
    }
  }
}
```

**Tick 500,000 - Mountain Forms (no culture exists):**

```json
{
  "eventType": "TerrainFormed",
  "tick": 500000,
  "entityId": "mountain_001",
  "payload": {
    "type": "Mountain",
    "elevation": 4.5, // 4.5 CLU = 4.5 km at Earth scale
    "primordialName": "Kâroth-ûr",
    "meaning": "Great Fire Mountain"
  }
}
```

No calendar dates exist yet—the world evolves in pure canonical time.

### 7.2 Example 2: Calendar Introduction

**Tick 10,500,000 - Elvish Culture Creates Calendar:**

```json
{
  "eventType": "CalendarCreated",
  "tick": 10500000,
  "entityId": "calendar_elvish",
  "payload": {
    "calendarId": "calendar_elvish",
    "name": "Elvish Reckoning",
    "cultureId": "culture_elvish_highborn",
    "originTick": 10500000,
    "eras": [
      {
        "name": "First Age",
        "startTick": 10500000,
        "resetsYearCount": true
      },
      {
        "name": "Second Age",
        "startTick": 13500000,
        "resetsYearCount": true
      }
    ]
  }
}
```

**Tick 11,000,000 - Culture Names Mountain:**

```json
{
  "eventType": "FeatureNamed",
  "tick": 11000000,
  "entityId": "mountain_001",
  "payload": {
    "cultureId": "culture_elvish_highborn",
    "culturalName": "Orodruin",
    "derivedFrom": "Kâroth-ûr → Elvish phonology",
    "localMeaning": "Mountain of Fire"
  },
  "calendarReferences": {
    "calendar_elvish": "Year 167 of the First Age"
  }
}
```

Same tick can now be displayed in Elvish calendar format.

### 7.3 Example 3: Multi-Scale Worlds

**Earth-Scale World (1 CLU = 1 km):**

```json
{
  "canonicalScale": {
    "lengthInMeters": 1000.0,
    "worldRadius": 6371.0
  }
}
```

- MinTownSpacing = 10.0 CLU → 10 km real-world
- Mt. Everest = 8.848 CLU → 8.848 km
- Region area = 100.0 CLU² → 100 km²

**Regional-Scale World (1 CLU = 100 m):**

```json
{
  "canonicalScale": {
    "lengthInMeters": 100.0,
    "worldRadius": 63710.0
  }
}
```

- MinTownSpacing = 10.0 CLU → 1 km real-world
- Tall building = 8.848 CLU → 884.8 m
- Region area = 100.0 CLU² → 1 km²

**Same canonical rules, different real-world interpretations!**

### 7.4 Example 4: Etymology Chain

**Query: Trace "linvaar" to Primordial**

```aql
LET word = DOCUMENT("lexemes", "lex_linvaar_modern_elvish")
FOR ancestor, edge IN 1..20 OUTBOUND word lexeme_derives_from
  RETURN {
    form: ancestor.abstractPhonology,
    language: DOCUMENT("languages", ancestor.languageId).name,
    tick: ancestor.createdTick,
    isPrimordial: ancestor.languageId == "primordial"
  }
```

**Result:**

```json
[
  {
    "form": "linvaar",
    "language": "Modern Elvish",
    "tick": 14000000,
    "isPrimordial": false
  },
  {
    "form": "lin",
    "language": "Classical Elvish",
    "tick": 12000000,
    "isPrimordial": false
  },
  {
    "form": "lina",
    "language": "Proto-Elvish",
    "tick": 10500000,
    "isPrimordial": false
  },
  { "form": "lîn", "language": "Primordial", "tick": 0, "isPrimordial": true }
]
```

Etymology traces through cultural languages back to "true form"!

---

## 8. Validation

### How to Verify This Specification

1. **Canonical Time**: Create events at various ticks, verify ordering, create calendars and format dates
2. **Canonical Space**: Define world scale, convert units, import real-world data, verify consistency
3. **Primordial Language**: Generate Primordial vocabulary, create terrain with true names, trace etymology

### Test Scenarios

**Scenario 1: Canonical Time Ordering**

1. Create 10,000 events with random ticks
2. Sort by tick
3. Verify strictly increasing order
4. Replay events in order
5. Verify world state matches original

**Scenario 2: Calendar Conversion**

1. Create Elvish Calendar (originTick = 10,500,000)
2. Format tick 11,000,000 → "Year 167 of First Age"
3. Format tick 10,000,000 → null (before calendar)
4. Parse "Year 167 of First Age" → tick 11,000,000
5. Verify round-trip accuracy

**Scenario 3: Canonical Scale Conversion**

1. Define Earth-scale (1 CLU = 1 km)
2. Create mountain: elevation = 8.848 CLU
3. Convert to meters: 8,848 m
4. Import real elevation: 8,848 m → 8.848 CLU
5. Verify round-trip accuracy

**Scenario 4: Primordial Etymology**

1. Create Primordial lexeme "lîn" (water) at tick 0
2. Create Proto-Elvish lexeme "lina" with etymology → "lîn"
3. Create Modern Elvish "linvaar" with etymology → "lina"
4. Query etymology chain
5. Verify chain: linvaar → lina → lîn (Primordial)

**Scenario 5: Multi-Calendar Display**

1. Create 3 calendars: Elvish, Dwarven, Human
2. Format tick 15,000,000 in all calendars
3. Verify different outputs:
   - Elvish: "Year 1500 of Second Age"
   - Dwarven: "Year 847 of Iron Crown"
   - Human: "1247 After Founding"
4. All represent same canonical tick

---

## 9. Open Questions

### Questions to Resolve Before Implementation

1. **Primordial Vocabulary Size**: How many root lexemes? 500? 1000?

   - **Impact**: Affects coverage of semantic fields
   - **Recommendation**: 500 for Phase 1 (expandable later)

2. **Calendar JSON vs Code**: Should complex calendars be JSON-defined or code-based?

   - **Options**:
     - A) JSON schema with interpreter (flexible, no recompile)
     - B) Code implementations (more powerful, requires recompile)
   - **Recommendation**: JSON for simple calendars, code for complex (hybrid)

3. **Primordial Phoneme Selection**: Should Primordial have ALL IPA sounds or curated subset?

   - **Resolution**: Curated subset (24 consonants, 10 vowels) - typologically consistent

4. **Time Scale Flexibility**: Should tick semantics be configurable per world or hardcoded?

   - **Resolution**: Tick is abstract; real-time mapping is metadata, not hardcoded

5. **Canonical Space 3D**: Should CanonicalLength support 3D coordinates (X, Y, Z)?

   - **Options**:
     - A) 2D + elevation (current)
     - B) Full 3D Point3D<CanonicalLength>
   - **Recommendation**: 2D + elevation for Phase 1, 3D for Phase 2 (volumetric)

6. **Primordial Name Determinism**: Should Primordial names be fully deterministic or have controlled variation?
   - **Resolution**: Fully deterministic based on seed + entity properties (reproducible)

---

**Next Steps:**

1. Review this specification with stakeholders
2. Create technical plan (plan.md) - HOW to implement
3. Break down into actionable tasks (tasks.md)
4. Begin Phase 1 implementation (schemas and value types)
