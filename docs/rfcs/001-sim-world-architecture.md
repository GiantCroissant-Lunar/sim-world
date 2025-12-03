# RFC-001: Sim-World Architecture - Traceable Procedural World Simulation

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

---

## 1. Executive Summary

**Sim-World** is a ground-up refactoring of **Build-World**, introducing:

1. **Blockchain-style Event Sourcing** - Every world change is an immutable, hash-chained event
2. **Graph-native Storage (ArangoDB)** - Perfect for evolution trees, lineage, and relationships
3. **Multi-Script Language Evolution** - Latin + CJK-style symbolic scripts with traceable etymology
4. **Rule Engine Orchestration** - Microsoft RulesEngine for policy-driven evolution
5. **OpenAPI-first Design** - Schema-driven APIs for AI/tool integration

This transforms procedural world generation from "magic happens, world appears" to **"every element has verifiable, replayable history"**.

---

## 2. Motivation: Why Refactor?

### 2.1 Build-World Pain Points (from RFC-020, RFC-019, RFC-023)

| Problem                 | Impact                                                                    |
| ----------------------- | ------------------------------------------------------------------------- |
| **God Objects**         | `TectonicsWorld` became a dumping ground (170+ lines)                     |
| **Monolithic Services** | `VoronoiTectonicsService` is 1400+ lines orchestrating 14 GPU pipelines   |
| **Static Generation**   | One-shot generation, no time-stepping simulation                          |
| **No Traceability**     | Can't answer "why does this word exist?" or "how did this mountain form?" |
| **Missing Evolution**   | Language/culture/species don't evolve over simulated time                 |

### 2.2 New Paradigm: Traceable PCG

With blockchain-style concepts:

- **Every mutation is recorded** - Species, languages, cultures, terrain
- **Hash-chain integrity** - Verify world wasn't tampered with
- **Complete lineage** - Click any element → see full ancestry tree
- **Replay from genesis** - Deterministic regeneration from seed + events
- **Multi-world storage** - Run parallel worlds without explosion

---

## 3. Core Architectural Concepts

### 3.1 World Hash Tree

```
GENESIS_HASH = SHA256(seed + params)
       │
       ├── Tectonics Hash Chain
       │   └── PlateUplift → Collision → ...
       │
       ├── Geology Hash Chain
       │   └── Erosion → Deposition → ...
       │
       ├── Climate Hash Chain
       │   └── IceAge → Warming → ...
       │
       ├── Species Hash Chain
       │   └── ProtoSlime → Slime → MegaSlime → ...
       │
       ├── Language Hash Chain
       │   └── ProtoElvish → ClassicalElvish → ModernElvish → ...
       │
       ├── Culture Hash Chain
       │   └── NomadA → SettledA → StateA → ...
       │
       └── History Hash Chain
           └── FoundingEvent → War → Treaty → ...

CURRENT_WORLD_HASH = Merkle(all layer hashes)
```

### 3.2 Event Sourcing Model

> **Authoritative Definition**: The canonical `WorldEvent` record with full documentation is in **RFC-002**. The sketch below is for quick reference.

```csharp
public record WorldEvent
{
    public Guid Id { get; init; }                // GUID in 'N' format (32 hex chars), globally unique
    public int SchemaVersion { get; init; }      // Event schema version (for migrations)
    public long Tick { get; init; }              // Canonical simulation tick (see RFC-004 CanonicalTick)
    public string EventType { get; init; }       // "SpeciesMutation", "SoundShift", "PlateUplift"
    public string DomainLayer { get; init; }     // "Geology", "Species", "Language", "Culture"
    public string EntityType { get; init; }      // "Species", "Language", "Culture", "Region"
    public string EntityId { get; init; }        // ID of affected entity
    public string PreviousHash { get; init; }    // Previous event hash (null for genesis)
    public string Hash { get; init; }            // SHA256(canonical JSON, see below)
    public JsonDocument Payload { get; init; }   // Event-specific data
    public string? CausalEventId { get; init; }  // Immediate cause (single upstream event)
    public string? CausalChainId { get; init; }  // Root cause chain ID (groups related events)
}
```

**Causality Semantics:**

- `CausalEventId` = The single event that directly triggered this event
- `CausalChainId` = Groups events into causal chains (e.g., "drought_chain_001" links Drought → Migration → CultureSplit)
- Chains start when a root-cause event occurs (no upstream cause)
- Chains end when no downstream events reference them
- UI can use `CausalChainId` to show "ripple effects" of major events

**Canonical Hash Computation:**

```csharp
// CRITICAL: Use sorted keys for deterministic hashing
var canonical = new {
    schemaVersion = evt.SchemaVersion,
    tick = evt.Tick,
    eventType = evt.EventType,
    domainLayer = evt.DomainLayer,
    entityType = evt.EntityType,
    entityId = evt.EntityId,
    payload = CanonicalJson.Serialize(evt.Payload), // Sorted keys!
    previousHash = previousHash ?? ""
};
var hash = SHA256(CanonicalJson.Serialize(canonical));
```

### 3.3 Graph Storage (ArangoDB)

```
Collections (Documents):
├── worlds              # WorldDefinition root documents
├── species             # Species nodes
├── languages           # Language nodes
├── cultures            # Culture nodes
├── settlements         # Settlement nodes
├── regions             # Geographic region nodes
├── events              # WorldEvent documents (hash-chained)
├── lexemes             # Abstract word meanings
├── orthforms           # Script-specific word forms
└── glyphs              # CJK-style character definitions

Edge Collections (Relationships):
├── evolves_from        # species→species, language→language
├── belongs_to          # settlement→culture, culture→state
├── located_in          # entity→region
├── derived_from        # lexeme→lexeme (etymology)
├── written_as          # lexeme→orthform→glyph
├── triggered_by        # event→event (causality)
├── borders             # region→region, state→state
└── trade_route         # settlement→settlement
```

### 3.4 Event Significance Policy

To prevent event spam and ensure meaningful traceability, all event emission must go through a significance policy:

```csharp
public interface IEventSignificancePolicy
{
    /// <summary>
    /// Determines if a candidate event should be emitted based on world state.
    /// </summary>
    bool ShouldEmit(WorldEvent candidate, IWorldStateContext stateContext);

    /// <summary>
    /// Returns the minimum interval (in ticks) between events of this type.
    /// </summary>
    long GetMinimumInterval(string eventType, string domainLayer);
}

// Example: Geology events only emit on "significant" changes
public class GeologySignificancePolicy : IEventSignificancePolicy
{
    public bool ShouldEmit(WorldEvent candidate, IWorldStateContext ctx)
    {
        // Only emit erosion events if terrain height changed by > 5%
        if (candidate.EventType == "Erosion")
        {
            var delta = candidate.Payload.GetProperty("heightDelta").GetDouble();
            return Math.Abs(delta) > 0.05;
        }
        return true; // Other events always emit
    }
}
```

**Policy Rules:**

- Each domain layer defines its own significance policy
- Policies are JSON-configurable for experimentation
- "Log what a historian would record" - not every micro-step

### 3.5 Data Flow Architecture

**CRITICAL RULE**: ECS systems must NEVER write directly to ArangoDB.

```
┌─────────────┐     ┌──────────────────┐     ┌─────────────┐     ┌──────────────┐     ┌──────────┐
│  ECS System │ ──► │  Domain Service  │ ──► │ Event Store │ ──► │ Repository   │ ──► │ ArangoDB │
└─────────────┘     └──────────────────┘     └─────────────┘     └──────────────┘     └──────────┘
       │                    │                      │
       │ (queries)          │ (emits events)       │ (persists)
       ▼                    ▼                      ▼
   Components          WorldEvent             Hash Chain
```

This ensures:

- All state changes are captured as events
- Hash chain integrity is maintained
- Replay/audit trail is complete
- Systems remain decoupled from storage

### 3.6 Integration with Build-World

Sim-World builds upon **build-world** as its **geometry and LOD provider**. The key integration points are:

- **build-world RFC-018**: Hierarchical Voronoi Subdivision with Hybrid Grid System
- **build-world RFC-021**: LiteDB + BruTile Storage (adopted: BruTile/MBTiles pattern only)

#### Build-World Provides:

| Capability               | RFC          | Description                                              |
| ------------------------ | ------------ | -------------------------------------------------------- |
| **Unified Cell Graph**   | RFC-018 §2   | `ICell`, `ICellGraph<T>`, `IScalarField<T>` abstractions |
| **Hierarchical Voronoi** | RFC-018 §3-4 | L0→L1→L2 subdivision with `HierarchicalVoronoiCell`      |
| **Hybrid Grid Overlay**  | RFC-018 §4.4 | Square/hex grid for tactical scales                      |
| **Zoom-Level Mapping**   | RFC-018 §3.2 | Planetary→Continental→Regional→Province→District         |
| **Tile Caching Pattern** | RFC-021 §3-4 | BruTile + MBTiles for rendered tile storage              |

#### Sim-World Consumes:

| Sim-World Concept           | Build-World Source        | Relationship                                     |
| --------------------------- | ------------------------- | ------------------------------------------------ |
| `Region` (RFC-008)          | `HierarchicalVoronoiCell` | Sim-world wraps geometry with history/events     |
| `RegionId`                  | `HierarchicalId`          | `region_{worldId}_{hierarchicalId}`              |
| Physical ECS grid (RFC-012) | `GridOverlayCell`         | Grid cells become ECS entities                   |
| Canonical units (RFC-004)   | World coordinates         | All build-world lengths are in `CanonicalLength` |

#### Division of Responsibility:

```
┌─────────────────────────────────────────────────────────────────────────┐
│                         Build-World (Geometry Layer)                     │
├─────────────────────────────────────────────────────────────────────────┤
│  • Cell topology: vertices, neighbors, parent-child                      │
│  • Voronoi generation and subdivision                                    │
│  • Grid overlay generation                                               │
│  • Point-in-polygon assignment                                           │
│  • Zoom-level to cell-level mapping                                      │
└─────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                         Sim-World (Simulation Layer)                     │
├─────────────────────────────────────────────────────────────────────────┤
│  • Event sourcing and hash chains                                        │
│  • Historical region state (formedTick, dissolvedTick)                   │
│  • Cross-layer attributes (culture, species, politics)                   │
│  • ECS simulation on grid/Voronoi cells                                  │
│  • Causality tracking                                                    │
└─────────────────────────────────────────────────────────────────────────┘
```

> **Key Principle**: Build-world owns "how polygons are shaped"; sim-world owns "what happened to them over time".

### 3.7 Tile Output & Map Interoperability

Sim-world uses **BruTile + MBTiles** as the canonical visualization tile format. This enables:

- **Standard map clients** - Worlds can be browsed in Mapsui, QGIS, MapTiler, mobile SDKs
- **OSM-style tile pyramid** - XYZ/TMS schema with quadtree structure (zoom → 4ᶻ tiles)
- **Efficient caching** - Rendered PNG/WebP tiles cached separately from structured data

#### Architecture (adapted from build-world RFC-021)

| Data Type            | Storage                      | Purpose                   |
| -------------------- | ---------------------------- | ------------------------- |
| **Structured Data**  | ArangoDB + event projections | Authoritative world state |
| **Rendered Tiles**   | MBTiles (SQLite)             | Visualization cache       |
| **Export Artifacts** | JSON files                   | MCP server, debugging     |

> **Key Insight**: Rendered tiles are **not** the world data—they are a visualization cache. The rendering pipeline converts ArangoDB projections → PNG/WebP images → MBTiles cache.

#### Why MBTiles?

- Industry standard format (SQLite-based)
- Interoperable with GIS ecosystem (QGIS, MapTiler, Leaflet)
- Single file per world for map tiles (`tiles.mbtiles`)
- BruTile provides .NET integration for Mapsui

> **Note**: Sim-world adopts the **BruTile/MBTiles pattern** from build-world RFC-021, but **not** LiteDB. Sim-world uses ArangoDB as its primary database (RFC-001 §3.3). MBTiles is used solely for visualization tile caching.

**See RFC-014 §7** for tile rendering pipeline details.

---

## 4. Domain Layers (Refactored from Build-World)

### 4.1 Layer Architecture (Contracts vs Plugins)

**Naming Principles:**

- `contracts/` = Interfaces, models, DTOs (NO behavior, NO external dependencies)
- `plugins/` = Implementations (HAS behavior, CAN have external dependencies)
- Folder name provides grouping → no need for redundant prefix in project names

```
┌─────────────────────────────────────────────────────────────────┐
│                    CONTRACTS (What)                              │
│            Interfaces + Models + DTOs (no behavior)              │
├─────────────────────────────────────────────────────────────────┤
│  SimWorld.Abstractions/       # Core primitives (base for all)   │
│  ├── IEventStore, IEvolutionSystem                               │
│  ├── WorldEvent (record)                                         │
│  └── Base ECS component markers                                  │
│                                                                   │
│  ─── TIME (Canonical vs Cultural) ───                            │
│  SimWorld.Time/               # Canonical time (THE truth)       │
│  ├── CanonicalTick (struct)   # Absolute monotonic counter       │
│  ├── ICanonicalClock          # Tick provider                    │
│  └── EpochMarker              # Geological/historical eras       │
│                                                                   │
│  SimWorld.Time.Calendar/      # Cultural time projections        │
│  ├── ICalendar                # Calendar interface               │
│  ├── CalendarDate             # Culture-specific date            │
│  └── CalendarDefinition       # JSON-driven calendar config      │
│                                                                   │
│  ─── LANGUAGE (Primordial → Cultural) ───                        │
│  SimWorld.Language/           # Base language contracts          │
│  ├── ILexeme, IOrthForm, IGlyph                                  │
│  └── Models/ (POCOs)                                             │
│                                                                   │
│  SimWorld.Language.Primordial/ # "True names" from tick 0        │
│  ├── IPrimordialLexeme        # Divine/true name interface       │
│  └── PrimordialLexeme         # Root of all etymology            │
│                                                                   │
│  SimWorld.Language.Script/    # Multi-script support             │
│  ├── IScript, ILatinScript, ICjkScript                           │
│  └── ISoundChangeRule, IScriptReformRule                         │
│                                                                   │
│  SimWorld.Geology/            # Geology domain contracts         │
│  SimWorld.Species/            # Species domain contracts         │
│  SimWorld.Culture/            # Culture domain contracts         │
│  SimWorld.Graph/              # Voronoi/spatial primitives       │
│  SimWorld.Spatial/            # Unified region model (see §4.3)  │
└─────────────────────────────────────────────────────────────────┘
           │
           │ references (contracts only depend on SimWorld.Abstractions)
           ▼
┌─────────────────────────────────────────────────────────────────┐
│                      PLUGINS (How)                               │
│              Implementations (has behavior)                      │
├─────────────────────────────────────────────────────────────────┤
│  SimWorld.Ecs/                # Arch ECS runtime infrastructure  │
│  ├── SimulationWorld, SystemScheduler                            │
│  └── BaseEvolutionSystem                                         │
│                                                                   │
│  SimWorld.Time.Runtime/       # Canonical clock implementation   │
│  SimWorld.Calendar.Engine/    # Calendar projection engine       │
│                                                                   │
│  SimWorld.Language.Evolution/ # Sound changes, drift, borrowing  │
│  SimWorld.Language.Generator/ # Primordial name generation       │
│  SimWorld.Script.Engine/      # Latin + CJK script rendering     │
│                                                                   │
│  SimWorld.Geology.Evolution/  # Tectonic/erosion simulation      │
│  SimWorld.Species.Evolution/  # Speciation, mutation, extinction │
│  SimWorld.Culture.Evolution/  # Cultural drift, state formation  │
│  SimWorld.Spatial.Evolution/  # Region splitting, merging, boundaries │
│                                                                   │
│  SimWorld.Rules/              # Microsoft.RulesEngine integration │
│  SimWorld.Storage.ArangoDB/   # ArangoDB event store adapter     │
│  SimWorld.Storage.File/       # File/snapshot handling           │
│  SimWorld.WebGPU/             # GPU compute (from Build-World)   │
└─────────────────────────────────────────────────────────────────┘
```

### 4.2 Comparison: Build-World → Sim-World

| Build-World                            | Sim-World                                               | Change                               |
| -------------------------------------- | ------------------------------------------------------- | ------------------------------------ |
| `TectonicsWorld` (god object)          | `GeologyLayer` + `ClimateLayer` + `HydrologyLayer`      | Split responsibilities (see RFC-005) |
| `VoronoiTectonicsService` (1400 lines) | `GeologyPhase` + `ClimatePhase` + pipeline orchestrator | Decomposed phases                    |
| No event log                           | `WorldEvent` + hash chain                               | Full traceability                    |
| Static generation                      | `IEvolutionEngine` with time-stepping                   | Dynamic simulation                   |
| Single language model                  | Multi-script (`LatinScript`, `CjkScript`)               | Script diversity                     |
| LiteDB storage                         | ArangoDB (graph + document)                             | Native graph queries                 |
| Ad-hoc history                         | Event-sourced `WorldHistoryProfile`                     | Replayable history                   |

### 4.3 Unified Spatial Model

**Problem**: Regions appear across geology, climate, hydrology, culture, and politics with overlapping definitions.

**Solution**: `SimWorld.Spatial/` provides a unified region contract:

> **Canonical Spatial Units**: All spatial measurements (distances, heights, areas, radii) use `CanonicalLength` units. Real-world interpretations (meters, kilometers) are defined per-world via `CanonicalScale`. See **RFC-004 §2.7** for the complete specification.

```csharp
/// <summary>
/// Unified region identifier used across all domain layers.
/// </summary>
 public record RegionId(string Value);

/// <summary>
/// Core spatial region - shared by geology, climate, culture, etc.
/// All distances and areas are in canonical units (see RFC-004).
/// </summary>
public interface IRegion
{
    RegionId Id { get; }
    RegionType Type { get; }           // Voronoi, Administrative, Biome, etc.
    Polygon Boundary { get; }          // Bounding polygon (WKT or GeoJSON)
    CanonicalArea Area { get; }        // Region area in canonical units
    long VersionTick { get; }          // Last modification tick
    RegionId? ParentId { get; }        // Hierarchical containment
}

public enum RegionType
{
    VoronoiCell,      // Base topology from Voronoi tessellation
    TectonicPlate,    // Geology layer
    ClimateZone,      // Climate layer
    Biome,            // Species layer
    CulturalArea,     // Culture layer
    PoliticalUnit,    // Political layer (state, province)
    Watershed         // Hydrology layer
}
```

**Key Principles:**

- All domain layers reference the same `RegionId`
- Region boundaries can evolve (split, merge, redraw)
- Changes emit `RegionSplit`, `RegionMerge`, `BoundaryChange` events
- Voronoi graph from Build-World provides base topology
- Detailed spatial model in **RFC-008** (planned)
- See **RFC-008** for region topology details and **RFC-012** for how regions are used as ECS components across Physical, Eco, and Socio-Cultural worlds

### 4.4 Simulation Phases & Tick Rates

**Problem**: Different domains evolve at vastly different timescales:

- Geology: millions of years per significant change
- Species: thousands to millions of years
- Culture: hundreds of years
- Politics: years to decades
- Language: decades to centuries

**Solution**: Simulation phases with configurable tick rates:

```csharp
public enum SimulationPhase
{
    Geological,    // 1 tick = ~100,000 years (plate tectonics, erosion)
    Biological,    // 1 tick = ~10,000 years (speciation, extinction)
    Cultural,      // 1 tick = ~100 years (cultural drift, settlement)
    Political,     // 1 tick = ~10 years (states, wars, treaties)
    Historical     // 1 tick = ~1 year (detailed history mode)
}

public interface ISimulationScheduler
{
    SimulationPhase CurrentPhase { get; }
    long TicksPerCanonicalUnit { get; }  // Conversion factor

    void TransitionTo(SimulationPhase phase);
    void RunPhase(SimulationPhase phase, long ticks);
}
```

**Phase Transitions:**

1. Start in `Geological` phase - form continents, mountains, rivers
2. Transition to `Biological` - evolve species, fill ecosystems
3. Transition to `Cultural` - develop cultures, languages, settlements
4. Transition to `Political` - form states, conduct diplomacy
5. Optionally enter `Historical` - detailed year-by-year simulation

---

## 5. Language Evolution System (New)

### 5.1 Three-Layer Model

```
Layer 1: Abstract Lexemes (Meaning)
├── id: "lex_river_001"
├── gloss: "river"
├── semanticField: "WATER"
├── partOfSpeech: "NOUN"
├── abstractPhonology: "lin"      # Language-independent underlying form
├── compoundComponents: null       # Or ["lex_water_001", "lex_flow_001"] for compounds
└── tickCreated: 0                 # Primordial = tick 0

Layer 2a: Latin-style Orthography
├── lexemeId: "lex_river_001"
├── scriptId: "latin"
├── surface: "linvaar"           # Written form
├── ipa: "/lin.vaːr/"            # Explicit phonemic realization
├── derivationChain: ["Proto-Elvish lin", "Sound shift ∅→v/_V", "Modern suffix -aar"]
└── tickCreated: 50000

Layer 2b: CJK-style Symbolic Script
├── lexemeId: "lex_river_001"
├── scriptId: "cjk"
├── radical: "WATER" (氵)
├── phoneticComponent: "LIN"
├── glyphCode: "U+E001" (Private Use Area, see below)
├── strokeCount: 8
└── simplifiedForm: "U+E101" (after script reform)
```

**Stable Glyph Code Generation:**
To prevent PUA collisions across multi-world or multi-script scenarios:

```csharp
// Deterministic glyph code based on lexeme + script
public static string GenerateGlyphCode(string lexemeId, string scriptId, string worldId)
{
    var input = $"{worldId}:{scriptId}:{lexemeId}";
    var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
    var offset = BitConverter.ToUInt16(hash, 0) % 6400; // 6400 slots per range

    // Use PUA Block: U+E000 to U+F8FF (6,400 code points)
    var codePoint = 0xE000 + offset;
    return $"U+{codePoint:X4}";
}
```

This ensures:

- Same lexeme + script + world = same glyph code (deterministic)
- Different worlds don't collide
- Codes are stable across regeneration

### 5.2 Evolution Mechanisms

```csharp
// Sound Change Rules (rule-based, not NLP)
public record SoundChangeRule(
    string Pattern,            // "t"
    string Replacement,        // "ts"
    string? EnvironmentBefore, // null
    string? EnvironmentAfter,  // "i"
    string? ConditionQuery     // "era == 'Classical'"
);

// Script Evolution Rules
public record ScriptReformRule(
    string RadicalBefore,
    string RadicalAfter,
    string Context,            // "When stroke count > 15"
    int EraApplied
);
```

### 5.3 Event Examples

```json
// Sound Shift Event
{
  "eventType": "SoundShift",
  "domainLayer": "Language",
  "entityType": "Language",
  "entityId": "lang_elvish_modern",
  "payload": {
    "ruleId": "ELV_SHIFT_05",
    "pattern": "k → tʃ / _e",
    "affectedLexemes": ["lex_king_001", "lex_keep_001"],
    "beforeForms": ["keno", "kep"],
    "afterForms": ["tʃeno", "tʃep"]
  },
  "previousHash": "abc123...",
  "hash": "def456..."
}

// CJK Simplification Event
{
  "eventType": "ScriptReform",
  "domainLayer": "Language",
  "entityType": "Script",
  "entityId": "script_cjk_elvish",
  "payload": {
    "reformName": "Great Simplification",
    "affectedGlyphs": 1247,
    "averageStrokeReduction": 4.2,
    "exampleChanges": [
      {"before": "U+E001 (12 strokes)", "after": "U+E101 (7 strokes)"}
    ]
  }
}
```

---

## 6. Technology Stack

### 6.1 Core Technologies

| Component         | Technology                                                                             | Rationale                                    |
| ----------------- | -------------------------------------------------------------------------------------- | -------------------------------------------- |
| **ECS Framework** | [Arch ECS](https://github.com/genaray/Arch)                                            | High-performance, cache-friendly, C# 11+     |
| **Database**      | ArangoDB Community Edition                                                             | Graph + Document, Apache 2.0, no data limits |
| **C# SDK**        | [ArangoDB.Client](https://github.com/ra0o0f/arangoclient.net) or generated via OpenAPI | LINQ support, async                          |
| **Rule Engine**   | [Microsoft.RulesEngine](https://github.com/microsoft/RulesEngine)                      | JSON-defined policies                        |
| **OpenAPI**       | [Microsoft.OpenAPI.NET](https://github.com/microsoft/OpenAPI.NET)                      | Schema-driven API design                     |
| **GPU Compute**   | Silk.NET + WebGPU (from Build-World)                                                   | Retained for terrain/climate                 |
| **Hashing**       | SHA256 (System.Security.Cryptography)                                                  | Event chain integrity                        |
| **Serialization** | System.Text.Json + QuickType                                                           | Schema-first DTOs                            |

### 6.2 Project Structure

**Key Principles:**

- **`contracts/`** = Interfaces, models, DTOs - the "what" (NO external dependencies)
- **`plugins/`** = Implementations - the "how" (CAN have external dependencies)
- **`hosts/`** = Executable applications with `SimWorld.Host.{Technology}` naming
- **Arch ECS** = Service-oriented architecture using Entity Component System pattern
- **`schemas/`** and **`scripts/`** live inside `project/` (project-specific assets)

```
sim-world/
├── docs/
│   ├── rfcs/                # Design documents
│   └── api/                 # Generated API docs
│
├── project/
│   ├── SimWorld.sln
│   │
│   ├── schemas/                          # JSON Schema definitions (project asset)
│   │   ├── world-event.schema.json
│   │   ├── lexeme.schema.json
│   │   └── ...
│   │
│   ├── scripts/                          # Build/generation scripts (project asset)
│   │   ├── generate-dtos.ps1
│   │   └── setup-arangodb.ps1
│   │
│   ├── contracts/                        # Interfaces + Models (NO behavior)
│   │   ├── SimWorld.Abstractions/        # Core primitives, base interfaces
│   │   ├── SimWorld.Time/                # Canonical time (CanonicalTick, epochs)
│   │   ├── SimWorld.Time.Calendar/       # Cultural calendar projections
│   │   ├── SimWorld.Language/            # Base language (ILexeme, IOrthForm)
│   │   ├── SimWorld.Language.Primordial/ # "True names" from tick 0
│   │   ├── SimWorld.Language.Script/     # Multi-script support
│   │   ├── SimWorld.Geology/             # Geology domain (IPlate, IRegion)
│   │   ├── SimWorld.Species/             # Species domain
│   │   ├── SimWorld.Culture/             # Culture domain
│   │   ├── SimWorld.Spatial/             # Unified region model (§4.3)
│   │   └── SimWorld.Graph/               # Voronoi/spatial primitives
│   │
│   ├── plugins/                          # Implementations (HAS behavior)
│   │   ├── SimWorld.Ecs/                 # Arch ECS runtime
│   │   ├── SimWorld.Time.Runtime/        # Canonical clock implementation
│   │   ├── SimWorld.Calendar.Engine/     # Calendar projection engine
│   │   ├── SimWorld.Language.Evolution/  # Sound changes, drift
│   │   ├── SimWorld.Language.Generator/  # Primordial name generation
│   │   ├── SimWorld.Script.Engine/       # Latin + CJK rendering
│   │   ├── SimWorld.Geology.Evolution/   # Tectonic simulation
│   │   ├── SimWorld.Species.Evolution/   # Species evolution
│   │   ├── SimWorld.Culture.Evolution/   # Cultural evolution
│   │   ├── SimWorld.Spatial.Evolution/   # Region splitting, merging
│   │   ├── SimWorld.Rules/               # Microsoft.RulesEngine
│   │   ├── SimWorld.Storage.ArangoDB/    # ArangoDB adapter
│   │   ├── SimWorld.Storage.File/        # File/snapshot handling
│   │   └── SimWorld.WebGPU/              # GPU compute (from Build-World)
│   │
│   ├── hosts/                            # Executable applications
│   │   ├── SimWorld.Host.Api/            # HTTP API (framework TBD)
│   │   ├── SimWorld.Host.Avalonia/       # Desktop visualizer (Avalonia)
│   │   └── SimWorld.Host.Mcp/            # MCP server for AI agents
│   │
│   └── tests/
│       ├── SimWorld.Tests.Unit/
│       ├── SimWorld.Tests.Integration/
│       └── SimWorld.Tests.Oracle/
│
└── Taskfile.yml                   # Build/test task runner
```

### 6.3 Arch ECS Architecture

Sim-World uses **[Arch ECS](https://github.com/genaray/Arch)** for service-oriented architecture:

```csharp
// Components = Data (no behavior)
public struct Position { public float X, Y; }
public struct SpeciesData { public string GenomeHash; public int Generation; }
public struct LanguageData { public string FamilyId; public int SpeakerCount; }
public struct CultureData { public string[] Traits; public string SettlementPattern; }

// Systems = Services (behavior, operates on components)
public class GeologyEvolutionSystem : BaseSystem<World, float>
{
    private QueryDescription _plateQuery = new QueryDescription().WithAll<Plate, Position>();

    public override void Update(in float deltaTime)
    {
        World.Query(in _plateQuery, (ref Plate plate, ref Position pos) => {
            // Evolution logic - emit WorldEvent on changes
        });
    }
}

public class LanguageEvolutionSystem : BaseSystem<World, float>
{
    private QueryDescription _langQuery = new QueryDescription().WithAll<LanguageData>();

    public override void Update(in float deltaTime)
    {
        // Apply sound changes, emit SoundShift events
    }
}

// World = Container for all entities and systems
// NOTE: This shows the conceptual single-world design.
// RFC-012 extends this to multiple domain-aligned ECS worlds
// (Physical, Eco, Socio-Cultural) for better separation of concerns.
//
// In the final implementation, SimulationWorld is a façade over multiple
// underlying Arch ECS worlds (Physical, Eco, Socio-Cultural), as defined
// in RFC-012. The façade presents a unified API while internally delegating
// to domain-specific worlds with their own tick rates and components.
public class SimulationWorld
{
    private readonly Arch.Core.World _ecsWorld;
    private readonly List<ISystem> _systems;

    public void Tick(long canonicalTick)
    {
        foreach (var system in _systems)
            system.Update(canonicalTick);
    }
}
```

**Benefits of Arch ECS:**

- **Cache-friendly** - Data-oriented design, components stored contiguously
- **Decoupled** - Systems don't depend on each other directly
- **Parallelizable** - Systems can run in parallel if they don't share components
- **Plugin-friendly** - Add new systems without touching existing code

---

## 7. Migration Strategy from Build-World

### Phase 1: Foundation (Weeks 1-2)

- [ ] Set up ArangoDB local dev environment (Docker)
- [ ] Create `SimWorld.Domain` with core events and hash chain
- [ ] Implement `WorldEvent` record and `EventStore`
- [ ] Port `VoronoiGraph` from Build-World

### Phase 2: Geology & Climate (Weeks 3-4)

- [ ] Port GPU pipelines to `SimWorld.WebGPU`
- [ ] Create `GeologyLayer` (from `TectonicsWorld`)
- [ ] Create `ClimateLayer` and `HydrologyLayer`
- [ ] Add event emission for geological processes

### Phase 3: Language System (Weeks 5-6)

- [ ] Implement `Lexeme`, `OrthForm`, `Glyph` models
- [ ] Create `LatinScript` and `CjkScript` generators
- [ ] Implement `SoundChangeEngine` with rule-based evolution
- [ ] Add language evolution events to hash chain

### Phase 4: Species & Culture (Weeks 7-8)

- [ ] Port `Culture`, `Settlement`, `State` models
- [ ] Add species evolution system (new)
- [ ] Implement cultural evolution engine
- [ ] Connect to rule engine for policy decisions

### Phase 5: Integration (Weeks 9-10)

- [ ] Create OpenAPI specification
- [ ] Generate C# SDK
- [ ] Build Avalonia visualizer
- [ ] Create MCP server for AI integration

---

## 8. Key Design Decisions

### 8.1 Why ArangoDB over SQL/LiteDB?

| Feature               | SQL/LiteDB            | ArangoDB            |
| --------------------- | --------------------- | ------------------- |
| Graph traversal       | Slow (recursive CTEs) | Native, fast        |
| Language family trees | Multiple joins        | Single query        |
| Species ancestry      | Complex queries       | `FOR v IN OUTBOUND` |
| Document flexibility  | Schema changes hard   | Natural             |
| Scale                 | Good                  | Better for graphs   |

### 8.2 Why Hash Chain over Real Blockchain?

- **Zero cost** - No gas fees, no network
- **Same traceability** - Every event is immutable and linked
- **Local development** - No crypto infrastructure
- **Deterministic replay** - Can regenerate world from genesis
- **Optional publish** - Can anchor milestones to real chain later

### 8.3 Why Rule Engine for Evolution?

- **Declarative policies** - JSON rules, not hard-coded logic
- **Conditional evolution** - "If empire, unify scripts"
- **Experimentation** - Swap rule files without recompiling
- **AI-friendly** - Agents can propose rule changes

---

## 9. Success Criteria

1. **Full Traceability**

   - Every lexeme has complete etymology chain
   - Every species has verifiable ancestry
   - Every terrain feature has geological history

2. **Replayability**

   - World can be regenerated from seed + genesis hash
   - Any historical state can be reconstructed
   - Hash verification passes for all events

3. **Multi-Script Support**

   - Same language rendered in Latin and CJK scripts
   - Script evolution (simplification, reform) tracked
   - Click any character → see derivation

4. **Performance**

   - Store 10M+ events without explosion
   - Graph queries return in < 100ms
   - Full world generation in < 5 minutes

5. **AI Integration**
   - MCP server exposes evolution functions
   - OpenAPI enables external tool integration
   - LLMs can query ancestry and generate lore

---

## 10. Open Questions

### Resolved in This RFC:

1. ~~**Granularity**: How often to emit events?~~ → Use `IEventSignificancePolicy` (§3.4)
2. ~~**CJK Rendering**: Use Unicode PUA or custom font?~~ → PUA with stable hash (§5.1)

### Still Open:

1. **Compression**: Should old events be archived/compressed? (Consider RFC for event archival)
2. **Forking**: How to handle "what-if" parallel timelines? (Consider branching world hash)
3. **Real Chain Anchoring**: Worth publishing world hashes to Ethereum/Solana?
4. **Population Dynamics**: How to model species/settlement population over time?
5. **Trait Evolution**: How do cultural traits evolve? (Need `CultureTraitEvolutionEvent`)
6. **Government Complexity**: Should states have succession rules, legitimacy, bureaucracy?
7. **Calendar Complexity**: Support for non-linear calendars (Mayan long-count style)?

---

## Appendix A: AQL Query Examples

```aql
// Get species ancestry tree (5 generations)
FOR v, e, p IN 1..5 OUTBOUND "species/slime_001" evolves_from
  RETURN { species: v, mutation: e }

// Get all sound changes for a language family
FOR lang IN languages
  FILTER lang.family == "Elvish"
  FOR event IN events
    FILTER event.entityId == lang._key AND event.eventType == "SoundShift"
    SORT event.tick
    RETURN { language: lang.name, event: event.payload }

// Get etymology of a word
FOR lex IN lexemes
  FILTER lex.gloss == "river"
  FOR v, e, p IN 1..10 OUTBOUND lex derived_from
    RETURN { form: v.protoForm, derivation: e.rule }
```

---

## Appendix A: Canonical Layer Order

The following layer order is canonical for **causality propagation** (RFC-010) and **projector execution** (RFC-009):

```
1. World       (Genesis, epochs, cataclysms)
2. Spatial     (Regions, boundaries, topology)
3. Geology     (Plates, terrain, volcanism)
4. Climate     (Temperature, rainfall, ice ages)
5. Hydrology   (Rivers, lakes, floods)
6. Species     (Organisms, evolution, extinction)
7. Culture     (Cultures, traits, values)
8. Settlement  (Towns, cities, population)
9. Political   (States, wars, treaties)
10. Language   (Languages, scripts, evolution)
```

**Rules**:

- Events flow **downward** (higher layers cannot cause events in lower layers)
- Projectors execute in this order during replay
- See RFC-010 §3.1 for causality rules

---

## Appendix B: Event Types by Domain

> **Note**: This appendix is the **canonical index** of event types. The RFC-002 JSON Schema `eventType` enum is illustrative and derives from this list. Domain RFCs (005–007) may introduce additional event types that should be added here.

| Domain         | Event Types                                                                                                                                                  |
| -------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| **Geology**    | PlateUplift, PlateCollision, Erosion, Deposition, Volcanism, SeaLevelChange, VolcanicEruption, ErosionEpochSummary, TerrainFormed                            |
| **Climate**    | IceAge, IceAgeStart, IceAgeEnd, Warming, MonsoonShift, DesertExpansion, Desertification, ClimateZoneShift                                                    |
| **Hydrology**  | RiverCourseChange, MegaFlood, LakeFormed, RiverDelta                                                                                                         |
| **Species**    | Speciation, Mutation, Extinction, Migration, Hybridization, PopulationShift, Bottleneck, Domestication                                                       |
| **Language**   | SoundShift, SemanticDrift, Borrowing, LanguageSplit, ScriptReform                                                                                            |
| **Culture**    | CultureSplit, TraitAdoption, TraitEvolution, MigrationStart, MigrationEnd, SettlementFounded, ValueShift, CalendarAdopted, CalendarReform, CalendarAbandoned |
| **Settlement** | PopulationGrowth, PopulationDecline, SettlementDestroyed, SettlementRebuilt                                                                                  |
| **Political**  | StateFormed, WarDeclared, TreatySigned, DynastyChange, Conquest, SuccessionCrisis, GovernmentChange                                                          |
| **Spatial**    | RegionSplit, RegionMerge, BoundaryChange, CoastlineShift                                                                                                     |
| **World**      | Genesis, EpochStart, EpochEnd, Cataclysm, DivineIntervention, PhaseTransition, FeatureNamed                                                                  |

---

## Appendix C: Companion RFCs

The following RFCs complete the Sim-World design:

| RFC         | Title                                      | Status   |
| ----------- | ------------------------------------------ | -------- |
| **RFC-008** | Spatial Model & Region Topology            | ✅ Draft |
| **RFC-009** | World State Materialization & Snapshots    | ✅ Draft |
| **RFC-010** | Cross-Layer Causality Rules                | ✅ Draft |
| **RFC-011** | Versioning & Migration Strategy            | ✅ Draft |
| **RFC-012** | ECS Architecture & Multi-World Strategy    | ✅ Draft |
| **RFC-013** | WebGPU Compute Pipeline Architecture       | ✅ Draft |
| **RFC-014** | Avalonia Desktop Host & Dev Inspector      | ✅ Draft |
| **RFC-015** | Temporal Terrain Keyframes                 | ✅ Draft |
| **RFC-016** | Tracery Text Generation                    | ✅ Draft |
| **RFC-017** | TimescaleDB Telemetry                      | ✅ Draft |
| **RFC-018** | Canonical Constants & Earth-Scale Defaults | ✅ Draft |
| **RFC-019** | Region Polygon Specification               | ✅ Draft |
| **RFC-020** | World Creation Pipeline                    | ✅ Draft |

---

_This RFC establishes the architectural foundation for Sim-World. Individual RFCs will detail each domain layer and evolution engine._
