# RFC-012: ECS Architecture & Multi-World Strategy

## Status: Implemented

## Author: (Planning Document)

## Created: 2024-12-02

## Updated: 2024-12-03 (Implemented core multi-world architecture)

## Depends On: RFC-001, RFC-002, RFC-004, RFC-005, RFC-008, RFC-009, RFC-010, Build-World RFC-018

---

## 1. Overview

This RFC defines how Sim-World organizes its ECS (Entity Component System) architecture using **multiple Arch ECS worlds** aligned to simulation domains. Rather than a single monolithic world or one world per tiny system, we adopt a **small number of ECS worlds grouped by simulation style and frequency**.

Key concepts:

1. **Domain-Aligned Worlds** - Separate ECS worlds for physical, ecological, and socio-cultural simulation
2. **Tick Rate Isolation** - Each world runs at its natural frequency
3. **Event-Mediated Communication** - Cross-world interaction via WorldEvent log, not direct references
4. **Simulation Orchestration** - Coordinated phase-based execution of worlds

---

## 2. Motivation

### 2.1 Why Multiple ECS Worlds?

RFC-001 defines a single `SimulationWorld` with one `Arch.Core.World` inside. As the simulation grows, this creates problems:

| Problem                | Impact                                                                                 |
| ---------------------- | -------------------------------------------------------------------------------------- |
| **Mixed Tick Rates**   | Geology runs per-epoch, culture runs per-year, requiring awkward skip logic            |
| **Coupling**           | Components from different domains share the same world, creating implicit dependencies |
| **Testing Difficulty** | Cannot run geology in isolation without loading culture/species components             |
| **Performance**        | All systems iterate over all entities, even when only one domain needs updates         |

### 2.2 Why Not One World Per Layer?

Having separate worlds for "Language", "War", "Trade", "Politics" is excessive:

| Problem                    | Impact                                                                |
| -------------------------- | --------------------------------------------------------------------- |
| **Coordination Overhead**  | Many small worlds need complex orchestration                          |
| **Shared State Explosion** | Culture/Politics/Language share many components (Settlements, States) |
| **Artificial Boundaries**  | War and Trade are both aspects of political simulation                |

### 2.3 The Sweet Spot: Domain-Aligned Worlds

Group by **simulation style and frequency**, not by layer:

```
┌─────────────────────────────────────────────────────────────────────────┐
│                        Simulation Domains                                │
├─────────────────────┬─────────────────────┬─────────────────────────────┤
│   Physical World    │    Eco World        │   Socio-Cultural World      │
│   (High Frequency)  │   (Medium Freq)     │   (Low Freq / Event-Driven) │
├─────────────────────┼─────────────────────┼─────────────────────────────┤
│ Tectonics           │ Species populations │ Cultures                    │
│ Erosion             │ Migration           │ States / Politics           │
│ Climate fields      │ Food webs           │ Settlements                 │
│ Fluids / Rivers     │ Carrying capacity   │ Trade routes                │
│ Vegetation grids    │ Extinction checks   │ Wars / Conflicts            │
│                     │                     │ Language evolution          │
├─────────────────────┼─────────────────────┼─────────────────────────────┤
│ Often GPU-backed    │ Numeric but entity- │ Discrete, event-driven      │
│ Big grids/heightmaps│ oriented (per region│ Much lower tick frequency   │
│ Tight loop epochs   │ populations)        │ "Run when inputs ready"     │
└─────────────────────┴─────────────────────┴─────────────────────────────┘
```

---

## 3. World Architecture

### 3.1 World Definitions

#### 3.1.1 Physical World

**Purpose**: Continuous, numeric, high-frequency simulation of terrain and climate.

**Spatial Discretization**: Physical World entities are spatially discretized using:

- **Voronoi cells** (L0-L2) for coarse aggregation (plates, realms, provinces)
- **Grid overlay** (L3+) for fine-grained ECS entities (terrain cells, climate cells)

This discretization comes from **build-world RFC-018**:

| Build-World Source             | Physical World Usage             |
| ------------------------------ | -------------------------------- |
| `ICellGraph<VoronoiGraphCell>` | Coarse region entities           |
| `ICellGraph<GridOverlayCell>`  | Fine-grained terrain cells       |
| `IScalarField<T>`              | Elevation, temperature, moisture |
| `IVectorField<T>`              | Wind, water flow                 |

All spatial values use **CanonicalLength** units (see RFC-004 §2.7).

**Components**:

````csharp
// Terrain
public record struct RegionRef(string RegionId);  // References RFC-008 Region
public record struct GridCellRef(int X, int Y);   // References build-world GridOverlayCell
public record struct HeightFieldRef(int BufferIndex);
public record struct PlateTag(string PlateId);

// Climate
public record struct ClimateCell(float Temperature, float Moisture, float Pressure);
public record struct RiverSegment(string UpstreamId, float FlowRate);

// GPU Integration
public record struct GpuBufferRef(int BufferId, int Offset, int Size);```

**Systems**:
- `TectonicsSystem` - Orchestrates GPU plate movement
- `ErosionSystem` - Orchestrates GPU erosion pipeline
- `ClimateSystem` - Runs climate field updates
- `HydrologySystem` - River flow and lake formation

**Tick**: High frequency (per-epoch in tight loop) or GPU-dispatched batches.

**Heightfield Initialization**:

On world creation, the Physical World must initialize its `HeightFieldRef` buffers from one of:

1. **`ProceduralTectonics` backend** (existing pipeline) – heightfield generated by tectonic and erosion simulation.
2. **External heightfield source** declared in world configuration (see RFC-005 §2.2 Terrain Sources).

When an external source is used:

1. The orchestrator obtains the external height data (e.g., from file, HTTP, or another service).
2. The data is converted into canonical units (RFC-004 §2.7).
3. The data is uploaded into GPU buffers via the buffer manager (RFC-013) and bound to `HeightFieldRef` components.
4. An `ExternalHeightfieldImported` event is emitted for each imported region/tile.

The Physical World never talks directly to the external storage; it only sees events + ECS components. The orchestrator and import layer are responsible for mapping external assets to events.

```csharp
/// <summary>
/// Service responsible for initializing heightfield data from external sources.
/// </summary>
public interface IHeightfieldInitializer
{
    /// <summary>
    /// Initialize heightfield buffers from the configured terrain source.
    /// </summary>
    /// <param name="config">Terrain configuration specifying the source.</param>
    /// <param name="bufferManager">GPU buffer manager for allocation and upload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of events describing the initialization.</returns>
    Task<IReadOnlyList<WorldEvent>> InitializeAsync(
        TerrainConfig config,
        IBufferManager bufferManager,
        CancellationToken ct = default);
}
````

#### 3.1.2 Eco World

**Purpose**: Population-level ecological simulation.

**Components**:

```csharp
public record struct SpeciesPopulation(string SpeciesId, long Population);
public record struct CarryingCapacity(long Capacity);
public record struct MigrationIntent(string TargetRegionId, float Probability);
public record struct TrophicLevel(int Level); // 1=producer, 2+=consumers
public record struct NicheRequirements(float MinTemp, float MaxTemp, float MinMoisture);
```

**Systems**:

- `PopulationGrowthSystem` - Apply carrying capacity and growth rates
- `MigrationSystem` - Move populations between regions
- `ExtinctionCheckSystem` - Remove populations below viability threshold
- `SpeciationTriggerSystem` - Detect isolation conditions for speciation events

**Tick**: Slower than physical (e.g., 1 eco-step per N physical epochs).

#### 3.1.3 Socio-Cultural World

**Purpose**: Discrete simulation of cultures, politics, and language.

**Components**:

```csharp
// Culture & Politics
public record struct Culture(string CultureId);
public record struct State(string StateId, string GovernmentType);
public record struct Settlement(string SettlementId, long Population);
public record struct CultureTrait(string TraitId, float Strength);

// Conflict & Trade
public record struct War(string WarId, string AggressorId, string DefenderId);
public record struct TradeRoute(string PartnerId, float Volume);

// Language
public record struct LanguageRef(string LanguageId);
public record struct LinguisticPressure(string ContactLanguageId, float Intensity);
```

**Systems**:

- `CulturalDriftSystem` - Gradual trait changes
- `PoliticalChangeSystem` - State formation, dissolution, succession
- `WarResolutionSystem` - Process active conflicts
- `TradeUpdateSystem` - Update trade relationships
- `LanguagePressureSystem` - Detect conditions for language split/merge

**Tick**: Much slower (per-year or event-driven: "run when we have new inputs").

### 3.2 World Registry

```csharp
/// <summary>
/// Registry of all ECS worlds in the simulation.
/// </summary>
public interface IWorldRegistry
{
    /// <summary>Gets the physical simulation world.</summary>
    IPhysicalWorld Physical { get; }

    /// <summary>Gets the ecological simulation world.</summary>
    IEcoWorld Eco { get; }

    /// <summary>Gets the socio-cultural simulation world.</summary>
    ISocioCulturalWorld SocioCultural { get; }

    /// <summary>Gets all worlds for iteration.</summary>
    IEnumerable<ISimWorld> AllWorlds { get; }
}

/// <summary>
/// Base interface for all simulation worlds.
/// </summary>
public interface ISimWorld
{
    /// <summary>The underlying Arch ECS world.</summary>
    World EcsWorld { get; }

    /// <summary>Domain name for logging and events.</summary>
    string DomainName { get; }

    /// <summary>Current tick within this world's time scale.</summary>
    long CurrentTick { get; }

    /// <summary>Step the world forward.</summary>
    /// <remarks>
    /// StepAsync must not directly write to the event store or external IO.
    /// All externalization must go through the orchestrator. This ensures
    /// ECS worlds remain pure and testable without database dependencies.
    /// </remarks>
    Task<IReadOnlyList<WorldEvent>> StepAsync(CancellationToken ct = default);

    /// <summary>Reset to initial state.</summary>
    void Reset();
}
```

### 3.3 Time Model

Each world has its own time scale, mapped to a global canonical tick:

```csharp
/// <summary>
/// Maps between world-local ticks and global canonical ticks.
/// </summary>
public interface ITickMapper
{
    /// <summary>Convert world-local tick to global canonical tick.</summary>
    long ToGlobalTick(string domainName, long worldTick);

    /// <summary>Convert global canonical tick to world-local tick.</summary>
    long ToWorldTick(string domainName, long globalTick);
}
```

**Key Distinctions:**

| Tick Type    | Scope                       | Usage                                              |
| ------------ | --------------------------- | -------------------------------------------------- |
| `WorldTick`  | Per-world (local)           | Internal ECS stepping, e.g., Eco.CurrentTick = 500 |
| `GlobalTick` | Simulation-wide (canonical) | `WorldEvent.Tick`, RFC-004 calendar mapping        |

**Example Mapping:**

```
Global Tick 1000:
├── Physical.WorldTick = 10000 (10x ratio)
├── Eco.WorldTick = 1000 (1x ratio)
└── SocioCultural.WorldTick = 100 (0.1x ratio)
```

The orchestrator maintains this mapping and ensures all `WorldEvent.Tick` values use the global canonical tick for consistency with RFC-002 and RFC-004.

### 3.4 Dependency Injection

Worlds are registered in DI as singletons (or scoped per simulation run):

```csharp
services.AddSingleton<IPhysicalWorld, PhysicalWorld>();
services.AddSingleton<IEcoWorld, EcoWorld>();
services.AddSingleton<ISocioCulturalWorld, SocioCulturalWorld>();
services.AddSingleton<IWorldRegistry, WorldRegistry>();
services.AddSingleton<ISimulationOrchestrator, SimulationOrchestrator>();
```

`IWorldRegistry` is a thin adapter over DI-resolved worlds. Tests inject stub/mock worlds via the same interface.

---

## 4. Simulation Orchestration

### 4.1 Phase-Based Execution

The orchestrator manages simulation phases, ensuring correct ordering and event flow:

```
┌──────────────────────────────────────────────────────────────────────────┐
│                        Simulation Tick Cycle                              │
├──────────────────────────────────────────────────────────────────────────┤
│                                                                          │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐    ┌───────────┐ │
│  │  Physical   │───►│    Eco      │───►│  Causality  │───►│  Socio-   │ │
│  │  World      │    │   World     │    │   Engine    │    │  Cultural │ │
│  │  .Step()    │    │   .Step()   │    │  .Process() │    │  .Step()  │ │
│  └─────────────┘    └─────────────┘    └─────────────┘    └───────────┘ │
│        │                  │                  │                  │        │
│        ▼                  ▼                  ▼                  ▼        │
│  ┌──────────────────────────────────────────────────────────────────┐   │
│  │                     Event Store (RFC-002)                         │   │
│  │  ErosionEpoch  │  Speciation  │  (derived)  │  CultureSplit      │   │
│  └──────────────────────────────────────────────────────────────────┘   │
│        │                                                                 │
│        ▼                                                                 │
│  ┌──────────────────────────────────────────────────────────────────┐   │
│  │                     Projectors (RFC-009)                          │   │
│  │  Update materialized views, build ECS snapshots                   │   │
│  └──────────────────────────────────────────────────────────────────┘   │
│                                                                          │
└──────────────────────────────────────────────────────────────────────────┘
```

### 4.2 Orchestrator Interface

```csharp
/// <summary>
/// Orchestrates simulation phases across all ECS worlds.
/// </summary>
public interface ISimulationOrchestrator
{
    /// <summary>Current global simulation tick.</summary>
    long GlobalTick { get; }

    /// <summary>Configuration for tick ratios between worlds.</summary>
    SimulationConfig Config { get; }

    /// <summary>
    /// Run one complete simulation cycle.
    /// Returns all events produced during this cycle.
    /// </summary>
    Task<IReadOnlyList<WorldEvent>> RunCycleAsync(CancellationToken ct = default);

    /// <summary>
    /// Run simulation until a condition is met or tick limit reached.
    /// </summary>
    Task<SimulationResult> RunUntilAsync(
        Func<long, bool> stopCondition,
        long maxTicks,
        CancellationToken ct = default);

    /// <summary>
    /// Pause/resume individual worlds for debugging.
    /// </summary>
    void SetWorldEnabled(string domainName, bool enabled);
}

public record SimulationConfig(
    int PhysicalTicksPerCycle = 10,
    int EcoTicksPerCycle = 1,
    int SocioCulturalTicksPerCycle = 1,
    bool RunCausalityBetweenPhases = true
);
```

### 4.3 Tick Ratio Example

```
Global Cycle 1:
├── Physical: ticks 1-10 (10 epochs of erosion/tectonics)
├── Eco: tick 1 (population growth, migration)
├── Causality: process events from Physical + Eco
├── Socio-Cultural: tick 1 (cultural drift, politics)
└── Commit all events to store

Global Cycle 2:
├── Physical: ticks 11-20
├── Eco: tick 2
...
```

---

## 5. Cross-World Communication

### 5.1 The Golden Rule

> **Cross-world communication is NEVER direct. It is ALWAYS mediated by:**
>
> 1. WorldEvent log (RFC-002)
> 2. Projected views / Arango collections (RFC-009)
> 3. Causality rules (RFC-010)

This ensures:

- Each world is independently testable
- Events provide complete audit trail
- Worlds can be replayed or skipped without breaking others

### 5.2 Data Flow Patterns

#### 5.2.1 Physical → Eco (via Projection)

```
Physical World                          Eco World
┌──────────────┐                       ┌──────────────┐
│ ErosionSystem│──┬─►ErosionEpoch─────►│ ClimateView  │
│              │  │   Event            │  (projected) │
│ ClimateSystem│──┘                    │              │
└──────────────┘                       │ NicheSystem  │
                                       │  reads view  │
                                       └──────────────┘
```

The Eco world **never queries Physical world ECS directly**. It reads projected views built from Physical events.

#### 5.2.2 Eco → Socio-Cultural (via Causality)

```
Eco World                    Causality Engine              Socio-Cultural World
┌──────────────┐            ┌─────────────────┐           ┌──────────────┐
│ Extinction   │───────────►│ If extinction   │──────────►│ Resource     │
│ Event        │            │ affects key     │  Famine   │ Stress       │
│              │            │ food species    │  Event    │ Component    │
└──────────────┘            │ → emit Famine   │           └──────────────┘
                            └─────────────────┘
```

RFC-010's causality engine emits derived events that the Socio-Cultural world processes.

### 5.3 Shared Read Models

Some data is needed by multiple worlds. These are **read-only projections**:

```csharp
/// <summary>
/// Region topology view, read by all worlds.
/// Built by RegionProjector from topology events.
/// </summary>
public interface IRegionTopologyView
{
    Task<RegionView> GetRegionAsync(string regionId);
    Task<IReadOnlyList<RegionView>> GetNeighborsAsync(string regionId);
    Task<IReadOnlyList<RegionView>> GetRegionsByBiomeAsync(string biome);
}

/// <summary>
/// Climate summary view, read by Eco and Socio-Cultural worlds.
/// Built by ClimateProjector from climate events.
/// </summary>
public interface IClimateView
{
    Task<ClimateData> GetClimateForRegionAsync(string regionId, long tick);
    Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(long tick);
}
```

---

## 6. Integration Points

### 6.1 With RFC-002 (Event Sourcing)

Each world's `StepAsync()` returns events that are appended to the global event store:

```csharp
public async Task<IReadOnlyList<WorldEvent>> RunCycleAsync(CancellationToken ct)
{
    var allEvents = new List<WorldEvent>();

    // Phase 1: Physical
    var physicalEvents = await _physical.StepAsync(ct);
    allEvents.AddRange(physicalEvents);
    await _eventStore.AppendAsync(physicalEvents, ct);

    // Phase 2: Eco
    var ecoEvents = await _eco.StepAsync(ct);
    allEvents.AddRange(ecoEvents);
    await _eventStore.AppendAsync(ecoEvents, ct);

    // Phase 3: Causality
    if (_config.RunCausalityBetweenPhases)
    {
        var derivedEvents = await _causalityEngine.ProcessAsync(allEvents, ct);
        allEvents.AddRange(derivedEvents);
        await _eventStore.AppendAsync(derivedEvents, ct);
    }

    // Phase 4: Socio-Cultural
    var socioEvents = await _socioCultural.StepAsync(ct);
    allEvents.AddRange(socioEvents);
    await _eventStore.AppendAsync(socioEvents, ct);

    return allEvents;
}
```

### 6.2 With RFC-009 (Materialization)

Projectors subscribe to events and update materialized views that worlds read:

```csharp
/// <summary>
/// Builds ECS world state from snapshot + events.
/// </summary>
public interface IEcsStateBuilder
{
    /// <summary>
    /// Reconstruct a world's ECS state at a given tick.
    /// </summary>
    Task<World> BuildWorldStateAsync(
        string domainName,
        WorldSnapshot? snapshot,
        IAsyncEnumerable<WorldEvent> eventsSinceSnapshot,
        CancellationToken ct = default);
}
```

### 6.3 With RFC-010 (Causality)

The causality engine runs between world steps:

```csharp
/// <summary>
/// Processes events and emits derived causal events.
/// </summary>
public interface ICausalityEngine
{
    /// <summary>
    /// Process new events and return any derived events.
    /// </summary>
    /// <param name="newEvents">
    /// Events produced in this cycle only. The orchestrator passes only events
    /// from the current cycle; the causality engine may query historical events
    /// from the event store if its rules need additional context.
    /// </param>
    Task<IReadOnlyList<WorldEvent>> ProcessAsync(
        IReadOnlyList<WorldEvent> newEvents,
        CancellationToken ct = default);
}
```

### 6.4 With RFC-013 (WebGPU)

Physical world systems orchestrate GPU pipelines:

```csharp
public class ErosionSystem : ISystem
{
    private readonly IGpuJobScheduler _gpu;

    public void Update(ref World world)
    {
        // Queue GPU erosion job
        var job = new ErosionJob(
            inputHeightfield: GetHeightfieldBuffer(),
            parameters: GetErosionParams()
        );

        var result = _gpu.ExecuteSync(job);

        // Emit summary event (not per-cell events)
        EmitEvent(new ErosionEpochSummary(
            Tick: _tick,
            TotalMaterialMoved: result.Stats.TotalMaterialMoved,
            RegionChanges: result.RegionDeltas
        ));
    }
}
```

### 6.5 With RFC-014 (Avalonia Host)

The host reads world state via the `IWorldStateReader` interface:

```csharp
/// <summary>
/// Read-only view of world state for UI.
/// </summary>
public interface IWorldStateReader
{
    Task<WorldSummary> GetWorldSummaryAsync(WorldId id);
    Task<IReadOnlyList<RegionView>> GetRegionsAsync(WorldId id, long tick);
    Task<IReadOnlyList<WorldEventView>> GetEventsAsync(WorldId id, long fromTick, long toTick);
    Task<EntityDetails> GetEntityDetailsAsync(string entityId);

    // ECS world inspection (debug mode)
    Task<EcsWorldSnapshot> GetEcsSnapshotAsync(string domainName);
}
```

---

## 7. Testing Strategy

### 7.1 Isolated World Testing

Each world can be tested independently:

```csharp
[Fact]
public async Task EcoWorld_PopulationGrowth_AppliesCarryingCapacity()
{
    // Arrange: create Eco world with stub data
    var world = new EcoWorld();
    world.AddEntity(new RegionRef("r1"), new SpeciesPopulation("s1", 100), new CarryingCapacity(150));

    // Act: step
    var events = await world.StepAsync();

    // Assert: population grew but capped
    var pop = world.GetComponent<SpeciesPopulation>("r1", "s1");
    Assert.True(pop.Population > 100 && pop.Population <= 150);
}
```

### 7.2 Integration Testing with Fake Projections

```csharp
[Fact]
public async Task SocioCultural_ReactsToFamineFromCausality()
{
    // Arrange: set up causality to emit Famine
    var causality = new MockCausalityEngine();
    causality.SetupEmit(new FamineEvent(...));

    // Act: run socio-cultural after causality
    var orchestrator = new SimulationOrchestrator(
        physical: new StubPhysicalWorld(),
        eco: new StubEcoWorld(),
        socioCultural: new SocioCulturalWorld(),
        causalityEngine: causality
    );

    var events = await orchestrator.RunCycleAsync();

    // Assert: migration or conflict event produced
    Assert.Contains(events, e => e.EventType == "CultureMigration" || e.EventType == "ResourceConflict");
}
```

### 7.3 Full Replay Testing

```csharp
[Fact]
public async Task FullReplay_ProducesSameEvents()
{
    // Run simulation
    var events1 = await RunSimulation(seed: 42, cycles: 100);

    // Replay from genesis
    var events2 = await RunSimulation(seed: 42, cycles: 100);

    // Same events (determinism check)
    Assert.Equal(events1.Count, events2.Count);
    for (int i = 0; i < events1.Count; i++)
    {
        Assert.Equal(events1[i].Hash, events2[i].Hash);
    }
}
```

### 7.4 Snapshot Rebuild Testing (RFC-009 Integration)

Verify that rebuilding ECS state from snapshot + event tail matches pure replay:

```csharp
[Fact]
public async Task SnapshotRebuild_MatchesPureReplay()
{
    // Run simulation to tick 1000
    await RunSimulation(seed: 42, cycles: 1000);

    // Take snapshot at tick 500
    var snapshot = await _snapshotService.CreateSnapshotAsync("Eco", tick: 500);

    // Get events from 501 to 1000
    var eventsTail = await _eventStore.GetEventsAsync(fromTick: 501, toTick: 1000);

    // Rebuild ECS state from snapshot + tail
    var rebuiltWorld = await _ecsStateBuilder.BuildWorldStateAsync(
        "Eco",
        snapshot,
        eventsTail.ToAsyncEnumerable());

    // Pure replay from genesis to 1000
    var pureReplayWorld = await _ecsStateBuilder.BuildWorldStateAsync(
        "Eco",
        snapshot: null,
        await _eventStore.GetEventsAsync(fromTick: 0, toTick: 1000).ToAsyncEnumerable());

    // Both should have identical ECS state
    AssertEcsWorldsEqual(rebuiltWorld, pureReplayWorld);
}
```

---

## 8. Performance Considerations

### 8.1 World Stepping

- **Physical World**: May run on GPU thread, batch multiple epochs per dispatch
- **Eco World**: CPU-bound, can be parallelized per-region
- **Socio-Cultural World**: Often fastest (fewer entities, lower frequency)

### 8.2 Event Batching

Worlds should batch events rather than emit per-change:

```csharp
// GOOD: Summary event
EmitEvent(new ErosionEpochSummary { RegionsAffected = 1500, TotalDelta = ... });

// BAD: Per-cell events (1500 events per epoch!)
foreach (var region in affectedRegions)
    EmitEvent(new RegionErosionEvent { RegionId = region.Id, ... });
```

### 8.3 Future Scaling

Multi-world architecture enables future optimizations:

- **Separate Threads**: Run Physical and Eco in parallel (after causality sync)
- **Separate Processes**: Physical world as WebGPU service
- **Selective Replay**: Only replay relevant world for a domain-specific query

---

## 9. Migration from Single World

### 9.1 Current State (RFC-001)

```csharp
public class SimulationWorld
{
    private readonly World _world; // Single Arch world
    // All layers in one world
}
```

### 9.2 Migration Steps

1. **Create World Registry** - Add `IWorldRegistry` with three world types
2. **Move Components** - Relocate components to appropriate world
3. **Add Orchestrator** - Implement phase-based execution
4. **Update Event Emitters** - Each world emits to shared store
5. **Update Projectors** - Read from all worlds' events
6. **Update Tests** - Test isolated and integrated scenarios

### 9.3 Backward Compatibility

- Existing events remain valid (same schema)
- Existing projectors work (same event types)
- API consumers see same materialized views

---

## 10. Open Questions

1. **Thread Safety**: Should worlds run on separate threads or always sequential?
2. **Dynamic Worlds**: Can we add/remove worlds at runtime (e.g., turn off culture for geology-only tests)?
3. **Distributed Execution**: Future RFC for running worlds on separate machines?
4. **Tick Alignment**: How to handle when Socio-Cultural needs mid-epoch Physical data?

---

## 11. Related RFCs

| RFC     | Relationship                                                   |
| ------- | -------------------------------------------------------------- |
| RFC-001 | Architecture overview, this RFC extends SimulationWorld design |
| RFC-002 | Event store that all worlds write to                           |
| RFC-009 | Projectors that build views from all worlds' events            |
| RFC-010 | Causality engine that runs between world phases                |
| RFC-013 | GPU pipelines invoked by Physical World                        |
| RFC-014 | Avalonia host reads world state via IWorldStateReader          |

---

## 12. Appendix: Component Ownership

### 12.1 Physical World Components

| Component        | Description                       |
| ---------------- | --------------------------------- |
| `RegionRef`      | Reference to region in topology   |
| `HeightFieldRef` | Index into GPU heightfield buffer |
| `PlateTag`       | Tectonic plate membership         |
| `ClimateCell`    | Temperature, moisture, pressure   |
| `RiverSegment`   | Flow rate, upstream connection    |
| `GpuBufferRef`   | Reference to GPU buffer data      |

### 12.2 Eco World Components

| Component           | Description                             |
| ------------------- | --------------------------------------- |
| `SpeciesPopulation` | Population count per species per region |
| `CarryingCapacity`  | Max sustainable population              |
| `MigrationIntent`   | Planned movement to another region      |
| `TrophicLevel`      | Position in food chain                  |
| `NicheRequirements` | Climate requirements for species        |

### 12.3 Socio-Cultural World Components

| Component            | Description                  |
| -------------------- | ---------------------------- |
| `Culture`            | Culture entity reference     |
| `State`              | Political entity reference   |
| `Settlement`         | Settlement with population   |
| `CultureTrait`       | Cultural characteristic      |
| `War`                | Active conflict              |
| `TradeRoute`         | Economic connection          |
| `LanguageRef`        | Reference to language entity |
| `LinguisticPressure` | Language contact pressure    |
