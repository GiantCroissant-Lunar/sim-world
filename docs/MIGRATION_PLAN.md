# Build-World → Sim-World Migration Plan

## Overview

This document outlines the phased migration from Build-World to Sim-World, introducing blockchain-style event sourcing, ArangoDB graph storage, and multi-script language evolution.

---

## Phase 0: Foundation Setup (Week 1)

### Goals

- Set up sim-world project structure
- Configure ArangoDB development environment
- Create core event sourcing infrastructure

### Tasks

#### 0.1 Project Scaffolding

```bash
# Create solution and projects
cd sim-world/project
dotnet new sln -n SimWorld

# Core projects
dotnet new classlib -n SimWorld.Domain -o core/SimWorld.Domain
dotnet new classlib -n SimWorld.Events -o core/SimWorld.Events
dotnet new classlib -n SimWorld.Evolution -o core/SimWorld.Evolution
dotnet new classlib -n SimWorld.Rules -o core/SimWorld.Rules

# Infrastructure projects
dotnet new classlib -n SimWorld.ArangoDB -o infrastructure/SimWorld.ArangoDB
dotnet new classlib -n SimWorld.Storage -o infrastructure/SimWorld.Storage

# Contracts
dotnet new classlib -n SimWorld.Contracts -o contracts/SimWorld.Contracts

# Host projects
dotnet new webapi -n SimWorld.Api -o hosts/SimWorld.Api
dotnet new console -n SimWorld.Cli -o hosts/SimWorld.Cli

# Test projects
dotnet new xunit -n SimWorld.Tests.Unit -o tests/SimWorld.Tests.Unit
dotnet new xunit -n SimWorld.Tests.Integration -o tests/SimWorld.Tests.Integration

# Add all to solution
dotnet sln add core/**/*.csproj
dotnet sln add infrastructure/**/*.csproj
dotnet sln add contracts/**/*.csproj
dotnet sln add hosts/**/*.csproj
dotnet sln add tests/**/*.csproj
```

#### 0.2 ArangoDB Setup

```bash
# Docker Compose for local development
# Create docker-compose.yml in project root
```

```yaml
# docker-compose.yml
version: "3.8"
services:
  arangodb:
    image: arangodb:latest
    container_name: simworld-arangodb
    environment:
      ARANGO_ROOT_PASSWORD: simworld_dev
    ports:
      - "8529:8529"
    volumes:
      - arangodb_data:/var/lib/arangodb3
      - arangodb_apps:/var/lib/arangodb3-apps

volumes:
  arangodb_data:
  arangodb_apps:
```

#### 0.3 Core Packages

```xml
<!-- SimWorld.Events.csproj -->
<ItemGroup>
  <PackageReference Include="System.Text.Json" Version="9.0.0" />
</ItemGroup>

<!-- SimWorld.ArangoDB.csproj -->
<ItemGroup>
  <PackageReference Include="ArangoDB.Client" Version="2.0.0" />
  <!-- OR generate via OpenAPI -->
</ItemGroup>

<!-- SimWorld.Rules.csproj -->
<ItemGroup>
  <PackageReference Include="RulesEngine" Version="5.0.3" />
</ItemGroup>
```

#### 0.4 Deliverables

- [ ] Solution compiles
- [ ] ArangoDB runs via Docker
- [ ] Basic `WorldEvent` record defined
- [ ] `IEventStore` interface defined
- [ ] First integration test passes

---

## Phase 1: Event Sourcing Core (Week 2)

### Goals

- Implement hash-chain event store
- Create ArangoDB adapter
- Build verification utilities

### Tasks

#### 1.1 WorldEvent Implementation

```csharp
// SimWorld.Events/WorldEvent.cs
public sealed record WorldEvent { ... }

// SimWorld.Events/EventHasher.cs
public static class EventHasher { ... }

// SimWorld.Events/ChainVerifier.cs
public static class ChainVerifier { ... }
```

#### 1.2 ArangoDB Event Store

```csharp
// SimWorld.ArangoDB/ArangoEventStore.cs
public class ArangoEventStore : IEventStore { ... }
```

#### 1.3 Database Schema Setup

```aql
// Create collections
db._create("worlds");
db._create("events");
db._createEdgeCollection("evolves_from");
db._createEdgeCollection("triggered_by");

// Create indexes
db.events.ensureIndex({ type: "persistent", fields: ["worldId", "tick"] });
db.events.ensureIndex({ type: "persistent", fields: ["entityType", "entityId"] });
db.events.ensureIndex({ type: "persistent", fields: ["eventType"] });
```

#### 1.4 Deliverables

- [ ] Events can be appended
- [ ] Hash chain is computed correctly
- [ ] Chain verification works
- [ ] Genesis events create valid chains
- [ ] Events persist to ArangoDB

---

## Phase 2: Port Voronoi & Geology (Weeks 3-4)

### Goals

- Port VoronoiGraph from Build-World
- Create GeologyLayer with event emission
- Integrate GPU pipelines

### What to Port (from Build-World)

| Source                                    | Target                                    | Changes                |
| ----------------------------------------- | ----------------------------------------- | ---------------------- |
| `Core/Graph/VoronoiGraph.cs`              | `SimWorld.Domain/Graph/`                  | Minor refactoring      |
| `Core/Domain/Tectonics/TectonicsWorld.cs` | `SimWorld.Domain/Geology/GeologyLayer.cs` | Split responsibilities |
| `WebGPU/Pipelines/*.cs`                   | `SimWorld.WebGPU/`                        | Keep as-is             |
| `Core/Domain/Climate/`                    | `SimWorld.Domain/Climate/`                | Add events             |

### Tasks

#### 2.1 VoronoiGraph Port

```csharp
// Copy and adapt from Build-World
// SimWorld.Domain/Graph/VoronoiGraph.cs
// SimWorld.Domain/Graph/VoronoiCell.cs
// SimWorld.Domain/Graph/VoronoiEdge.cs
```

#### 2.2 GeologyLayer (New)

```csharp
// SimWorld.Domain/Geology/GeologyLayer.cs
public class GeologyLayer
{
    public required string WorldId { get; init; }
    public required VoronoiGraph Graph { get; init; }
    public required List<TectonicPlate> Plates { get; init; }
    public required float[] HeightMap { get; init; }
    public required float[] AgeMap { get; init; }

    // Events
    private readonly IEventStore _events;

    public async Task ApplyUpliftAsync(int plateId, float amount, long tick)
    {
        // Apply uplift...

        // Emit event
        await _events.AppendAsync(
            WorldId, "PlateUplift", "Geology", "Plate", plateId.ToString(),
            JsonDocument.Parse($"{{\"amount\": {amount}}}"),
            tick);
    }
}
```

#### 2.3 GPU Pipeline Integration

```csharp
// Copy WebGPU folder from Build-World
// Keep pipelines mostly unchanged
// Add event emission hooks
```

#### 2.4 Deliverables

- [ ] VoronoiGraph generates correctly
- [ ] Plates assigned to cells
- [ ] HeightMap computed via GPU
- [ ] Geological events logged
- [ ] Can replay geology from events

---

## Phase 3: Climate & Hydrology (Week 5)

### Goals

- Port climate simulation
- Add ClimateLayer with events
- Create HydrologyLayer

### Tasks

#### 3.1 ClimateLayer

```csharp
// SimWorld.Domain/Climate/ClimateLayer.cs
public class ClimateLayer
{
    public float[] TemperatureMap { get; private set; }
    public float[] PrecipitationMap { get; private set; }
    public float[] MoistureMap { get; private set; }
    public int[] BiomeMap { get; private set; }
}
```

#### 3.2 HydrologyLayer

```csharp
// SimWorld.Domain/Hydrology/HydrologyLayer.cs
public class HydrologyLayer
{
    public bool[] OceanMap { get; private set; }
    public byte[] FlowDirectionMap { get; private set; }
    public float[] FlowAccumulationMap { get; private set; }
    public List<RiverSegment> Rivers { get; private set; }
}
```

#### 3.3 Deliverables

- [ ] Temperature/precipitation computed
- [ ] Rivers extracted
- [ ] Biomes classified
- [ ] Climate events logged (IceAge, Warming, etc.)

---

## Phase 4: Language System (Weeks 6-7)

### Goals

- Implement three-layer language model
- Create sound change engine
- Build CJK script generator

### Tasks

#### 4.1 Core Models

```csharp
// SimWorld.Domain/Language/Language.cs
// SimWorld.Domain/Language/Lexeme.cs
// SimWorld.Domain/Language/OrthForm.cs
// SimWorld.Domain/Language/Glyph.cs
```

#### 4.2 Sound Change Engine

```csharp
// SimWorld.Evolution/Language/SoundChangeEngine.cs
public class SoundChangeEngine : ISoundChangeEngine { ... }
```

#### 4.3 CJK Script Generator

```csharp
// SimWorld.Evolution/Language/CjkScriptGenerator.cs
public class CjkScriptGenerator : ICjkScriptGenerator { ... }
```

#### 4.4 Rule Engine Policies

```json
// SimWorld.Rules/Policies/language-evolution.json
{
  "WorkflowName": "LanguageEvolutionPolicies",
  "Rules": [ ... ]
}
```

#### 4.5 Deliverables

- [ ] Languages can be created
- [ ] Lexemes have Latin + CJK forms
- [ ] Sound changes apply correctly
- [ ] Etymology chains tracked
- [ ] Language events logged

---

## Phase 5: Species & Culture (Weeks 8-9)

### Goals

- Create species evolution system
- Port cultural models with events
- Implement political dynamics

### Tasks

#### 5.1 Species System

```csharp
// SimWorld.Domain/Species/Species.cs
// SimWorld.Domain/Species/Genome.cs
// SimWorld.Evolution/Species/SpeciesEvolutionEngine.cs
```

#### 5.2 Cultural Models

```csharp
// Port and adapt from Build-World
// SimWorld.Domain/Culture/Culture.cs
// SimWorld.Domain/Culture/Settlement.cs
// SimWorld.Domain/Culture/State.cs
```

#### 5.3 Deliverables

- [ ] Species can speciate
- [ ] Mutations tracked
- [ ] Cultures evolve
- [ ] States form/collapse
- [ ] All events logged

---

## Phase 6: API & Integration (Week 10)

### Goals

- Create REST API
- Build MCP server
- Create visualization tools

### Tasks

#### 6.1 OpenAPI Specification

```yaml
# SimWorld.Api/openapi.yaml
openapi: 3.0.0
info:
  title: Sim-World API
  version: 1.0.0
paths:
  /worlds:
    get: ...
    post: ...
  /worlds/{worldId}/events:
    get: ...
  /worlds/{worldId}/species/{speciesId}/ancestry:
    get: ...
  /worlds/{worldId}/languages/{languageId}/etymology/{lexemeId}:
    get: ...
```

#### 6.2 MCP Server

```csharp
// For AI agent integration
// SimWorld.Mcp/McpServer.cs
```

#### 6.3 Deliverables

- [ ] REST API functional
- [ ] OpenAPI spec published
- [ ] MCP server operational
- [ ] Basic visualizer works

---

## Data Migration Strategy

### Option A: Fresh Start (Recommended)

- Don't migrate existing Build-World data
- Use Build-World as reference for algorithms
- Generate new worlds with full event history

### Option B: Partial Migration

- Export Build-World world to JSON
- Create "ImportedWorld" genesis event
- No historical events (snapshot only)

### Recommendation

**Use Option A** - The value of Sim-World is the event history. Importing existing worlds without history defeats the purpose.

---

## Risk Mitigation

| Risk                                | Mitigation                                     |
| ----------------------------------- | ---------------------------------------------- |
| ArangoDB learning curve             | Start with simple queries, add complexity      |
| Performance with millions of events | Implement snapshots early                      |
| CJK rendering complexity            | Use Unicode PUA, defer font generation         |
| Rule engine complexity              | Start with simple rules, iterate               |
| GPU pipeline integration            | Keep Build-World pipelines unchanged initially |

---

## Success Metrics

### Phase Completion Criteria

- [ ] All unit tests pass
- [ ] Integration tests pass
- [ ] Can generate a world with 1M+ events
- [ ] Can verify entire hash chain
- [ ] Can replay world from genesis
- [ ] Etymology query returns full chain
- [ ] Species ancestry query works
- [ ] Both Latin and CJK scripts generate

### Performance Targets

| Metric                          | Target  |
| ------------------------------- | ------- |
| Event append                    | < 5ms   |
| Chain verification (10K events) | < 1s    |
| Etymology query (20 hops)       | < 100ms |
| Full world generation           | < 5 min |
| Snapshot restore                | < 10s   |

---

## Timeline Summary

| Week | Phase | Focus               |
| ---- | ----- | ------------------- |
| 1    | 0     | Foundation Setup    |
| 2    | 1     | Event Sourcing Core |
| 3-4  | 2     | Voronoi & Geology   |
| 5    | 3     | Climate & Hydrology |
| 6-7  | 4     | Language System     |
| 8-9  | 5     | Species & Culture   |
| 10   | 6     | API & Integration   |

**Total: ~10 weeks for core functionality**

---

## Next Steps

1. Review this plan
2. Approve RFCs 001-003
3. Begin Phase 0 scaffolding
4. Set up CI/CD for sim-world
5. Start weekly progress reviews
