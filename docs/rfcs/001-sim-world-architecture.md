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

| Problem | Impact |
|---------|--------|
| **God Objects** | `TectonicsWorld` became a dumping ground (170+ lines) |
| **Monolithic Services** | `VoronoiTectonicsService` is 1400+ lines orchestrating 14 GPU pipelines |
| **Static Generation** | One-shot generation, no time-stepping simulation |
| **No Traceability** | Can't answer "why does this word exist?" or "how did this mountain form?" |
| **Missing Evolution** | Language/culture/species don't evolve over simulated time |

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

```csharp
public record WorldEvent
{
    public Guid Id { get; init; }
    public long Tick { get; init; }              // Simulation time
    public string EventType { get; init; }       // "SpeciesMutation", "SoundShift", "PlateUplift"
    public string DomainLayer { get; init; }     // "Geology", "Species", "Language", "Culture"
    public string EntityType { get; init; }      // "Species", "Language", "Culture", "Region"
    public string EntityId { get; init; }        // ID of affected entity
    public string PreviousHash { get; init; }    // Previous event hash (null for genesis)
    public string Hash { get; init; }            // SHA256(Tick + Type + Entity + Payload + PrevHash)
    public JsonDocument Payload { get; init; }   // Event-specific data
    public string? CausalEventId { get; init; }  // What triggered this event?
}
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
│  SimWorld.Graph/              # Voronoi/spatial contracts        │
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
│                                                                   │
│  SimWorld.Rules/              # Microsoft.RulesEngine integration │
│  SimWorld.Storage.ArangoDB/   # ArangoDB event store adapter     │
│  SimWorld.Storage.File/       # File/snapshot handling           │
│  SimWorld.WebGPU/             # GPU compute (from Build-World)   │
└─────────────────────────────────────────────────────────────────┘
```

### 4.2 Comparison: Build-World → Sim-World

| Build-World | Sim-World | Change |
|-------------|-----------|--------|
| `TectonicsWorld` (god object) | `GeologyLayer` + `ClimateLayer` + `HydrologyLayer` | Split responsibilities |
| `VoronoiTectonicsService` (1400 lines) | `GeologyPhase` + `ClimatePhase` + pipeline orchestrator | Decomposed phases |
| No event log | `WorldEvent` + hash chain | Full traceability |
| Static generation | `IEvolutionEngine` with time-stepping | Dynamic simulation |
| Single language model | Multi-script (`LatinScript`, `CjkScript`) | Script diversity |
| LiteDB storage | ArangoDB (graph + document) | Native graph queries |
| Ad-hoc history | Event-sourced `WorldHistoryProfile` | Replayable history |

---

## 5. Language Evolution System (New)

### 5.1 Three-Layer Model

```
Layer 1: Abstract Lexemes (Meaning)
├── id: "lex_river_001"
├── gloss: "river"
├── semanticField: "WATER"
├── partOfSpeech: "NOUN"
└── protoForm: "lin" (underlying phonological form)

Layer 2a: Latin-style Orthography
├── lexemeId: "lex_river_001"
├── scriptId: "latin"
├── surface: "linvaar"
├── derivationChain: ["Proto-Elvish lin", "Sound shift ∅→v/_V", "Modern suffix -aar"]
└── tickCreated: 50000

Layer 2b: CJK-style Symbolic Script
├── lexemeId: "lex_river_001"
├── scriptId: "cjk"
├── radical: "WATER" (氵)
├── phoneticComponent: "LIN"
├── glyphCode: "U+E001" (Private Use Area)
├── strokeCount: 8
└── simplifiedForm: "U+E101" (after script reform)
```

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

| Component | Technology | Rationale |
|-----------|------------|-----------|
| **ECS Framework** | [Arch ECS](https://github.com/genaray/Arch) | High-performance, cache-friendly, C# 11+ |
| **Database** | ArangoDB Community Edition | Graph + Document, Apache 2.0, no data limits |
| **C# SDK** | [ArangoDB.Client](https://github.com/ra0o0f/arangoclient.net) or generated via OpenAPI | LINQ support, async |
| **Rule Engine** | [Microsoft.RulesEngine](https://github.com/microsoft/RulesEngine) | JSON-defined policies |
| **OpenAPI** | [Microsoft.OpenAPI.NET](https://github.com/microsoft/OpenAPI.NET) | Schema-driven API design |
| **GPU Compute** | Silk.NET + WebGPU (from Build-World) | Retained for terrain/climate |
| **Hashing** | SHA256 (System.Security.Cryptography) | Event chain integrity |
| **Serialization** | System.Text.Json + QuickType | Schema-first DTOs |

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

| Feature | SQL/LiteDB | ArangoDB |
|---------|------------|----------|
| Graph traversal | Slow (recursive CTEs) | Native, fast |
| Language family trees | Multiple joins | Single query |
| Species ancestry | Complex queries | `FOR v IN OUTBOUND` |
| Document flexibility | Schema changes hard | Natural |
| Scale | Good | Better for graphs |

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

1. **Granularity**: How often to emit events? Every tick? Every significant change?
2. **Compression**: Should old events be archived/compressed?
3. **Forking**: How to handle "what-if" parallel timelines?
4. **CJK Rendering**: Use Unicode PUA or custom font?
5. **Real Chain Anchoring**: Worth publishing world hashes to Ethereum/Solana?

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

## Appendix B: Event Types by Domain

| Domain | Event Types |
|--------|-------------|
| **Geology** | PlateUplift, PlateCollision, Erosion, Deposition, Volcanism, SeaLevelChange |
| **Climate** | IceAge, Warming, MonsoonShift, DesertExpansion |
| **Species** | Speciation, Mutation, Extinction, Migration, Hybridization |
| **Language** | SoundShift, SemanticDrift, Borrowing, LanguageSplit, ScriptReform |
| **Culture** | CultureSplit, TraitAdoption, MigrationStart, SettlementFounded |
| **Political** | StateFormed, WarDeclared, TreatySigned, DynastyChange, Conquest |
| **World** | EpochStart, EpochEnd, Cataclysm, DivineIntervention |

---

*This RFC establishes the architectural foundation for Sim-World. Individual RFCs will detail each domain layer and evolution engine.*
