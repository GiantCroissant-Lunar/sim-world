# Sim-World

**Traceable Procedural World Simulation** - A ground-up refactoring of Build-World with hash-chained event sourcing, graph-native storage, and multi-script language evolution.

## Vision

Transform procedural world generation from "magic happens, world appears" to **"every element has verifiable, replayable history"**.

Every species, language, culture, terrain feature, and historical event is:

- **Traceable** - Full ancestry/etymology chain
- **Verifiable** - Hash-chained event log
- **Replayable** - Regenerate from seed + genesis hash
- **Queryable** - Graph database for relationships

## Core Philosophical Concepts

### 1. Canonical Time

**Time exists before calendars.** The simulation runs on **ticks** - an absolute, monotonic counter independent of any culture's calendar system.

- Tick 0 = World Genesis
- Ticks 1-1M = Geological formation (no life)
- Ticks 1M-10M = Species evolution (no sentience)
- Ticks 10M+ = Cultures emerge, invent calendars

Calendars are **cultural projections** of canonical time. At tick 15,000,000:

- Canonical: `Tick 15,000,000`
- Elvish: `"Year 1500 of the Second Age"`
- Dwarven: `"Year of the Iron Crown, 847"`

### 2. Primordial Language

**The world has a language before any culture exists.** Every terrain feature, species, and concept has a "true name" in the Primordial tongue from tick 0.

Cultural languages are "corrupted echoes" - they derive from Primordial through:

- Imperfect initial hearing
- Sound changes over time
- Semantic drift

```
PRIMORDIAL: "lîn" (flowing water)
    ├── Proto-Elvish: "lina"
    │   └── Modern Elvish: "linvaar"
    └── Proto-Dwarven: "luhn"
        └── Mountain Dwarven: "lun"
```

This enables:

- Consistent naming before cultures exist
- Complete etymology tracing to root
- "True name" magic/lore systems
- Translation anchors across languages

### 3. Hash-Chain Traceability

Every world change is an **immutable, hash-chained event** (blockchain-style without gas fees):

```
Genesis → PlateUplift → Erosion → Speciation → SoundShift → ...
   │           │           │           │            │
   └─hash──────┴─hash──────┴─hash──────┴─hash───────┘
```

No actual blockchain infrastructure - just the hash chain concept for:

- Immutability verification
- Tamper detection
- Ordered replay
- Full audit trail

## Key Differences from Build-World

| Build-World            | Sim-World                              |
| ---------------------- | -------------------------------------- |
| One-shot generation    | Tick-driven evolution                  |
| Static world state     | Event-sourced history                  |
| LiteDB storage         | ArangoDB (graph + document)            |
| Single Latin script    | Multi-script (Latin + CJK-style)       |
| Ad-hoc history         | Hash-chained event log                 |
| Calendar-centric time  | Canonical ticks + calendar projections |
| No primordial language | True names from tick 0                 |
| God objects            | Domain-driven design                   |

## Multi-Script Languages

Same language can be rendered in multiple scripts:

- **Latin**: `linvaar` (alphabetic)
- **CJK-style**: `氵林` (radical + phonetic)

Both trace back to the same Primordial root with full etymology.

## Graph-Native Storage

ArangoDB enables queries like:

```aql
// Get species ancestry tree (10 generations)
FOR v IN 1..10 OUTBOUND "species/slime_001" evolves_from
    RETURN v

// Trace word to Primordial root
FOR v, e IN 1..20 OUTBOUND "lexemes/linvaar" derived_from
    RETURN { form: v.protoForm, language: v.languageId, isPrimordial: v.languageId == "primordial" }
```

## Technology Stack

| Component     | Technology                                   |
| ------------- | -------------------------------------------- |
| ECS Framework | Arch ECS (high-performance, cache-friendly)  |
| Database      | ArangoDB (Graph/Doc) + QuestDB (Time Series) |
| C# SDK        | ArangoDB.Client or OpenAPI-generated         |
| Rule Engine   | Microsoft.RulesEngine                        |
| API Schema    | Microsoft.OpenAPI.NET                        |
| GPU Compute   | Silk.NET + WebGPU (from Build-World)         |
| Hashing       | SHA256 (local hash-chain, no blockchain)     |

## Infrastructure

All services run on **Mac Mini M4** (juis-mac-mini, 100.79.159.89) via Docker, accessed from Windows via Tailscale:

- **ArangoDB** (`:8529`) - Graph database for world simulation
- **QuestDB** (`:9000`) - Time series database for metrics
- **PostgreSQL** (`:5432`) - Letta memory storage
- **Letta** (`:8283`) - AI agent memory/context management

**Development**: Windows with .NET 9 → connects to Mac Mini services

**See**: [INFRASTRUCTURE_SETUP.md](docs/INFRASTRUCTURE_SETUP.md) for complete setup guide

```
sim-world/
├── docs/
│   ├── rfcs/                   # Design documents
│   │   ├── 001-sim-world-architecture.md
│   │   ├── 002-event-sourcing-hash-chain.md
│   │   ├── 003-multi-script-language-evolution.md
│   │   └── 004-canonical-time-primordial-language.md
│   └── api/                    # Generated API docs
│
├── project/
│   ├── SimWorld.sln
│   ├── schemas/                # JSON Schema definitions (project asset)
│   ├── scripts/                # Build/generation scripts (project asset)
│   │
│   ├── contracts/              # Interfaces + Models (NO behavior)
│   │   ├── SimWorld.Abstractions/      # Core primitives
│   │   ├── SimWorld.Time/              # Canonical time (ticks, epochs)
│   │   ├── SimWorld.Time.Calendar/     # Cultural calendar projections
│   │   ├── SimWorld.Language/          # Base language contracts
│   │   ├── SimWorld.Language.Primordial/ # "True names" from tick 0
│   │   ├── SimWorld.Language.Script/   # Multi-script (Latin, CJK)
│   │   ├── SimWorld.Geology/
│   │   ├── SimWorld.Species/
│   │   ├── SimWorld.Culture/
│   │   └── SimWorld.Graph/
│   │
│   ├── plugins/                # Implementations (HAS behavior)
│   │   ├── SimWorld.Ecs/               # Arch ECS runtime
│   │   ├── SimWorld.Time.Runtime/      # Clock implementation
│   │   ├── SimWorld.Calendar.Engine/   # Calendar projection
│   │   ├── SimWorld.Language.Evolution/ # Sound changes, drift
│   │   ├── SimWorld.Language.Generator/ # Primordial name gen
│   │   ├── SimWorld.Script.Engine/     # Script rendering
│   │   ├── SimWorld.Geology.Evolution/
│   │   ├── SimWorld.Species.Evolution/
│   │   ├── SimWorld.Culture.Evolution/
│   │   ├── SimWorld.Rules/
│   │   ├── SimWorld.Storage.ArangoDB/
│   │   └── SimWorld.WebGPU/
│   │
│   ├── hosts/                  # Executable applications
│   │   ├── SimWorld.Host.Api/      # HTTP API (framework TBD)
│   │   ├── SimWorld.Host.Avalonia/ # Desktop visualizer
│   │   └── SimWorld.Host.Mcp/      # MCP server for AI
│   │
│   └── tests/
│
└── Taskfile.yml                # Build/test task runner
```

## RFCs

| RFC                                                        | Title                                | Status |
| ---------------------------------------------------------- | ------------------------------------ | ------ |
| [001](docs/rfcs/001-sim-world-architecture.md)             | Sim-World Architecture               | Draft  |
| [002](docs/rfcs/002-event-sourcing-hash-chain.md)          | Event Sourcing & Hash Chain          | Draft  |
| [003](docs/rfcs/003-multi-script-language-evolution.md)    | Multi-Script Language Evolution      | Draft  |
| [004](docs/rfcs/004-canonical-time-primordial-language.md) | Canonical Time & Primordial Language | Draft  |

## Migration from Build-World

### What Carries Over

- Voronoi graph generation
- GPU compute pipelines (WebGPU)
- Climate simulation algorithms
- Biome classification
- Basic cultural models

### What's New

- Event sourcing layer
- ArangoDB integration
- Hash-chain verification
- Multi-script language system
- Rule engine orchestration
- Species evolution tracking
- Graph-based queries

### What's Refactored

- `TectonicsWorld` → `GeologyLayer` + `ClimateLayer` + `HydrologyLayer`
- `VoronoiTectonicsService` → Phase-based pipeline orchestrator
- Static history → Event-sourced `WorldHistoryProfile`
- Single language model → Three-layer lexeme/orthography/glyph system

## Getting Started

### Prerequisites

**On Windows (development machine):**

- .NET 9 SDK
- Python 3.8+ (for pre-commit hooks)
- Node.js (for some pre-commit hooks)
- PowerShell (for script validation)
- Tailscale (for Mac Mini connectivity)
- Git

**On Mac Mini (infrastructure host):**

- Docker Desktop or Docker Engine + Compose
- Tailscale
- OpenAI API key (for cost-effective embeddings)

### Code Quality

This project uses **pre-commit hooks** to ensure code quality and consistency. See [Pre-commit Setup](docs/PRE_COMMIT_SETUP.md) for installation and usage.

```bash
# Install pre-commit hooks (one-time setup)
pip install pre-commit
pre-commit install

# Run hooks manually on all files
pre-commit run --all-files
```

### Infrastructure Setup

**On Mac Mini:**

```bash
cd /path/to/sim-world

# Configure environment
cp .env.example .env
# Edit .env and add your OPENAI_API_KEY

# Start all services (ArangoDB, PostgreSQL, Letta)
docker compose up -d

# Verify
docker compose ps
```

**On Windows:**

```bash
# Test connectivity
ping juis-mac-mini

# Access services:
# - ArangoDB: http://juis-mac-mini:8529 (root/simworld_dev)
# - Letta API: http://juis-mac-mini:8283
```

See [INFRASTRUCTURE_SETUP.md](docs/INFRASTRUCTURE_SETUP.md) for detailed setup, troubleshooting, and usage.

### Build

```bash
cd project
dotnet build
```

## Development Philosophy

1. **Schema-First** - Define JSON schemas before code
2. **Event-Sourced** - Log events, derive state
3. **Graph-Native** - Model relationships as edges
4. **Rule-Driven** - Policies in JSON, not hard-coded
5. **ECS Architecture** - Arch ECS for decoupled, parallelizable systems
6. **Core/Plugins** - Essential contracts in core, extended features in plugins
7. **Traceable** - Every element has verifiable history

## License

[TBD]
