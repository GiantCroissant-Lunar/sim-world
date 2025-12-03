# RFC-013: WebGPU Compute Pipeline Architecture

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-02

## Updated: 2024-12-02 (Added external heightfield initialization to buffer layout)

## Depends On: RFC-001, RFC-002, RFC-005, RFC-012

---

## 1. Overview

This RFC defines how Sim-World uses **WebGPU compute shaders** to accelerate high-resolution simulations like tectonics, erosion, and climate. The design ensures GPU operations remain **traceable** and **deterministic** within the event-sourced architecture.

Key concepts:

1. **Job-Based GPU Execution** - Discrete GPU jobs with defined inputs/outputs
2. **CPU-Side Event Emission** - GPU results summarized as WorldEvents
3. **Deterministic Computation** - Same inputs → same outputs for replay
4. **Buffer Lifecycle Management** - Efficient GPU memory allocation and reuse

---

## 2. Motivation

### 2.1 Why GPU Compute?

High-resolution terrain and climate simulation involves:

| Simulation | Grid Size | Operations per Epoch                        |
| ---------- | --------- | ------------------------------------------- |
| Tectonics  | 2048×2048 | Plate movement, collision detection         |
| Erosion    | 2048×2048 | Hydraulic + thermal erosion per cell        |
| Climate    | 1024×1024 | Temperature, moisture, pressure propagation |

CPU simulation of 4M+ cells is too slow for interactive development. GPU compute provides **100-1000x speedup** for these embarrassingly parallel operations.

### 2.2 Why WebGPU (vs CUDA/Vulkan)?

| Aspect             | WebGPU                | CUDA        | Vulkan        |
| ------------------ | --------------------- | ----------- | ------------- |
| **Cross-platform** | Yes (via Silk.NET)    | NVIDIA only | Complex setup |
| **Future Browser** | Direct web deployment | No          | No            |
| **API Complexity** | Medium                | Low         | High          |
| **C# Bindings**    | Silk.NET              | Community   | Silk.NET      |

WebGPU via [Silk.NET](https://github.com/dotnet/Silk.NET) provides the best balance of portability and capability.

### 2.3 Integration Challenge

The challenge is integrating GPU compute with event sourcing:

- Events must capture **what changed**, not 4M per-cell values
- GPU results must be **deterministic** for replay
- Buffer management must be **efficient** without leaking memory

---

## 3. Technology Stack

### 3.1 Components

```
┌─────────────────────────────────────────────────────────────────────┐
│                        SimWorld.WebGPU                               │
├─────────────────────────────────────────────────────────────────────┤
│                                                                     │
│  ┌─────────────┐    ┌─────────────────┐    ┌─────────────────────┐ │
│  │ Silk.NET    │    │ Job Scheduler   │    │ Buffer Manager      │ │
│  │ WebGPU      │◄───│ & Pipeline      │◄───│ (HeightField, etc.) │ │
│  │ Bindings    │    │ Executor        │    │                     │ │
│  └─────────────┘    └─────────────────┘    └─────────────────────┘ │
│        │                    │                        │              │
│        ▼                    ▼                        ▼              │
│  ┌─────────────┐    ┌─────────────────┐    ┌─────────────────────┐ │
│  │ GPU Device  │    │ Compute Shaders │    │ Result Aggregators  │ │
│  │ & Queue     │    │ (WGSL)          │    │ (for events)        │ │
│  └─────────────┘    └─────────────────┘    └─────────────────────┘ │
│                                                                     │
└─────────────────────────────────────────────────────────────────────┘
```

### 3.2 Dependencies

```xml
<PackageReference Include="Silk.NET.WebGPU" Version="2.21.0" />
<PackageReference Include="Silk.NET.Windowing" Version="2.21.0" />
```

### 3.3 Supported Environments

| Platform      | Backend             | Status  |
| ------------- | ------------------- | ------- |
| Windows 10/11 | Dawn (via Silk.NET) | Primary |
| Linux         | Dawn                | Future  |
| macOS         | Dawn                | Future  |
| Web (future)  | Native WebGPU       | Planned |

### 3.4 Package Organization

**Core infrastructure** and **domain job types** are separated to avoid circular dependencies:

| Package                | Contents                                                      | Dependencies                   |
| ---------------------- | ------------------------------------------------------------- | ------------------------------ |
| `SimWorld.WebGPU.Core` | `IGpuJob`, `IGpuJobScheduler`, `IBufferManager`, base shaders | Silk.NET only                  |
| `SimWorld.Geology.Gpu` | `TectonicsJob`, `ErosionJob`, geology shaders                 | WebGPU.Core, Geology contracts |
| `SimWorld.Climate.Gpu` | `ClimateJob`, climate shaders                                 | WebGPU.Core, Climate contracts |

**Key principle**: `SimWorld.WebGPU.Core` has no domain knowledge. Domain packages define their own job types and shaders that depend on the core.

---

## 4. Job Model

### 4.1 GPU Job Definition

Each GPU operation is a **job** with defined inputs, outputs, and parameters:

```csharp
/// <summary>
/// Base interface for all GPU compute jobs.
/// </summary>
public interface IGpuJob
{
    /// <summary>Unique job type identifier.</summary>
    string JobType { get; }

    /// <summary>Parameters for the shader (uniforms).</summary>
    IReadOnlyDictionary<string, object> Parameters { get; }

    /// <summary>Input buffers required by the shader.</summary>
    IReadOnlyList<BufferBinding> InputBuffers { get; }

    /// <summary>Output buffers written by the shader.</summary>
    IReadOnlyList<BufferBinding> OutputBuffers { get; }

    /// <summary>Workgroup dispatch dimensions.</summary>
    (uint X, uint Y, uint Z) DispatchSize { get; }
}

public record BufferBinding(
    string Name,
    int BufferId,
    int Offset,
    int Size,
    BufferUsage Usage
);
```

### 4.2 Concrete Job Types

#### 4.2.1 Tectonics Job

```csharp
public record TectonicsJob : IGpuJob
{
    public string JobType => "Tectonics";

    public required int HeightfieldBufferId { get; init; }
    public required int PlateMapBufferId { get; init; }
    public required int PlateVelocitiesBufferId { get; init; }

    public required float DeltaTime { get; init; }
    public required float SubductionRate { get; init; }
    public required float CollisionUpliftRate { get; init; }
    public required uint Seed { get; init; }

    // IGpuJob implementation
    public IReadOnlyDictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["deltaTime"] = DeltaTime,
        ["subductionRate"] = SubductionRate,
        ["collisionUpliftRate"] = CollisionUpliftRate,
        ["seed"] = Seed
    };
    // ...
}
```

#### 4.2.2 Erosion Job

```csharp
public record ErosionJob : IGpuJob
{
    public string JobType => "Erosion";

    public required int HeightfieldBufferId { get; init; }
    public required int WaterMapBufferId { get; init; }
    public required int SedimentMapBufferId { get; init; }

    public required int Iterations { get; init; }
    public required float RainRate { get; init; }
    public required float Evaporation { get; init; }
    public required float SedimentCapacity { get; init; }
    public required float ThermalRate { get; init; }
    public required uint Seed { get; init; }
    // ...
}
```

#### 4.2.3 Climate Job

```csharp
public record ClimateJob : IGpuJob
{
    public string JobType => "Climate";

    public required int TemperatureBufferId { get; init; }
    public required int MoistureBufferId { get; init; }
    public required int PressureBufferId { get; init; }
    public required int HeightfieldBufferId { get; init; } // Read-only input

    public required float SolarConstant { get; init; }
    public required float AxialTilt { get; init; }
    public required float OrbitalPosition { get; init; } // Season
    public required int SimulationSteps { get; init; }
    public required uint Seed { get; init; }
    // ...
}
```

### 4.3 Job Scheduler

```csharp
/// <summary>
/// Schedules and executes GPU compute jobs.
/// </summary>
public interface IGpuJobScheduler
{
    /// <summary>
    /// Execute a job synchronously and return results.
    /// </summary>
    Task<GpuJobResult> ExecuteAsync(IGpuJob job, CancellationToken ct = default);

    /// <summary>
    /// Queue multiple jobs for batch execution.
    /// </summary>
    Task<IReadOnlyList<GpuJobResult>> ExecuteBatchAsync(
        IReadOnlyList<IGpuJob> jobs,
        CancellationToken ct = default);

    /// <summary>
    /// Check if GPU is available.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// GPU device capabilities.
    /// </summary>
    GpuCapabilities Capabilities { get; }
}

public record GpuJobResult(
    string JobType,
    bool Success,
    TimeSpan ExecutionTime,
    GpuJobStats Stats,
    string? ErrorMessage = null
);

public record GpuJobStats(
    long TotalCellsProcessed,
    float MinValue,
    float MaxValue,
    float MeanValue,
    IReadOnlyDictionary<string, float> CustomMetrics
);
```

---

## 5. Data Flow

### 5.1 CPU ↔ GPU Flow

```
┌────────────────────────────────────────────────────────────────────────┐
│                           Simulation Cycle                              │
├────────────────────────────────────────────────────────────────────────┤
│                                                                        │
│  1. ECS System (CPU)              2. GPU Execution                     │
│  ┌────────────────────┐          ┌────────────────────┐               │
│  │ ErosionSystem      │          │ erosion.wgsl       │               │
│  │ - Build ErosionJob │─────────►│ - Process cells    │               │
│  │ - Set parameters   │          │ - Update buffers   │               │
│  └────────────────────┘          └────────────────────┘               │
│           │                                │                           │
│           │                                ▼                           │
│           │                      ┌────────────────────┐               │
│           │                      │ StatsAggregator    │               │
│           │                      │ (GPU → CPU readback│               │
│           │                      │  small summary)    │               │
│           │                      └────────────────────┘               │
│           │                                │                           │
│           ▼                                ▼                           │
│  3. Event Emission (CPU)                                               │
│  ┌────────────────────────────────────────────────────────────────┐   │
│  │ ErosionEpochSummary {                                          │   │
│  │   Tick: 42,                                                    │   │
│  │   TotalMaterialMoved: 15234.5,                                 │   │
│  │   MaxElevationDelta: 12.3,                                     │   │
│  │   RegionsAffected: ["r_001", "r_002", "r_015"],               │   │
│  │   Seed: 0xDEADBEEF                                             │   │
│  │ }                                                              │   │
│  └────────────────────────────────────────────────────────────────┘   │
│                                                                        │
└────────────────────────────────────────────────────────────────────────┘
```

### 5.2 Buffer Binding

Arch ECS components reference GPU buffers via indices:

```csharp
// In Physical World (RFC-012)
public record struct HeightFieldRef(int BufferIndex);
public record struct GpuBufferRef(int BufferId, int Offset, int Size);

// Buffer manager maintains the mapping
public interface IBufferManager
{
    /// <summary>Allocate a new GPU buffer.</summary>
    int AllocateBuffer(int size, BufferUsage usage);

    /// <summary>Upload CPU data to GPU buffer.</summary>
    Task UploadAsync(int bufferId, ReadOnlyMemory<byte> data, CancellationToken ct = default);

    /// <summary>Download GPU buffer to CPU.</summary>
    Task<Memory<byte>> DownloadAsync(int bufferId, CancellationToken ct = default);

    /// <summary>Get buffer for shader binding.</summary>
    GpuBuffer GetBuffer(int bufferId);

    /// <summary>Release a buffer.</summary>
    void ReleaseBuffer(int bufferId);
}
```

### 5.3 Result Aggregation

GPU jobs produce **summary statistics**, not per-cell data, for events:

```csharp
/// <summary>
/// Aggregates GPU results into event-friendly summaries.
/// </summary>
public interface IResultAggregator
{
    /// <summary>
    /// Compute statistics from a buffer (runs small GPU reduction shader).
    /// </summary>
    Task<BufferStats> ComputeStatsAsync(int bufferId, CancellationToken ct = default);

    /// <summary>
    /// Compare two buffers and identify changed regions.
    /// </summary>
    Task<IReadOnlyList<string>> FindChangedRegionsAsync(
        int beforeBufferId,
        int afterBufferId,
        float threshold,
        CancellationToken ct = default);
}

public record BufferStats(
    float Min,
    float Max,
    float Mean,
    float StdDev,
    long NonZeroCount
);
```

---

## 6. Shader Architecture

### 6.1 Shader Organization

```
project/shaders/
├── common/
│   ├── math.wgsl           # Shared math utilities
│   ├── noise.wgsl          # Deterministic noise functions
│   └── sampling.wgsl       # Buffer sampling utilities
├── tectonics/
│   ├── plate_movement.wgsl
│   ├── collision.wgsl
│   └── subduction.wgsl
├── erosion/
│   ├── hydraulic.wgsl
│   ├── thermal.wgsl
│   └── sediment_transport.wgsl
├── climate/
│   ├── temperature.wgsl
│   ├── moisture.wgsl
│   └── pressure.wgsl
└── aggregation/
    ├── reduction.wgsl      # Min/max/sum reduction
    └── region_delta.wgsl   # Per-region change detection
```

### 6.2 Shader Example: Hydraulic Erosion

```wgsl
// erosion/hydraulic.wgsl

struct Params {
    grid_width: u32,
    grid_height: u32,
    rain_rate: f32,
    evaporation: f32,
    sediment_capacity: f32,
    erosion_speed: f32,
    deposit_speed: f32,
    seed: u32,
}

@group(0) @binding(0) var<uniform> params: Params;
@group(0) @binding(1) var<storage, read_write> heightfield: array<f32>;
@group(0) @binding(2) var<storage, read_write> water: array<f32>;
@group(0) @binding(3) var<storage, read_write> sediment: array<f32>;

// Deterministic hash for reproducibility
fn hash(x: u32) -> u32 {
    var h = x;
    h = h ^ (h >> 16u);
    h = h * 0x85ebca6bu;
    h = h ^ (h >> 13u);
    h = h * 0xc2b2ae35u;
    h = h ^ (h >> 16u);
    return h;
}

fn random(seed: u32, x: u32, y: u32) -> f32 {
    let h = hash(seed ^ hash(x) ^ hash(y << 16u));
    return f32(h) / f32(0xFFFFFFFFu);
}

@compute @workgroup_size(16, 16, 1)
fn main(@builtin(global_invocation_id) global_id: vec3<u32>) {
    let x = global_id.x;
    let y = global_id.y;

    if (x >= params.grid_width || y >= params.grid_height) {
        return;
    }

    let idx = y * params.grid_width + x;

    // Add rainfall (deterministic based on seed)
    let rain = random(params.seed, x, y) * params.rain_rate;
    water[idx] = water[idx] + rain;

    // Calculate gradient and flow direction
    // ... erosion logic ...

    // Evaporation
    water[idx] = max(0.0, water[idx] - params.evaporation);
}
```

### 6.3 Determinism Requirements

For replay (RFC-002), GPU computations must be **deterministic**:

1. **Seeded Random** - All noise/random functions use explicit seed
2. **Consistent Ordering** - Workgroups execute in defined order
3. **Floating-Point Stability** - Use consistent precision (f32)
4. **No Data Races** - Careful buffer access patterns

```csharp
// Every job includes its seed
public record ErosionJob : IGpuJob
{
    public required uint Seed { get; init; } // Derived from world seed + tick
}

// Seed derivation
uint ComputeJobSeed(uint worldSeed, long tick, string jobType)
{
    var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{worldSeed}:{tick}:{jobType}"));
    return BitConverter.ToUInt32(hash, 0);
}
```

---

## 7. Performance Optimization

### 7.1 Buffer Strategies

#### 7.1.1 Double Buffering

For iterative simulations (erosion with many iterations):

```csharp
public class DoubleBuffer
{
    private readonly int _bufferA;
    private readonly int _bufferB;
    private bool _aIsSource = true;

    public int Source => _aIsSource ? _bufferA : _bufferB;
    public int Target => _aIsSource ? _bufferB : _bufferA;

    public void Swap() => _aIsSource = !_aIsSource;
}
```

#### 7.1.2 Tile Processing

For grids larger than GPU memory:

```csharp
public record TileConfig(
    int TileSize = 512,
    int Overlap = 16 // For edge effects
);

public async Task ProcessLargeGridAsync(int gridWidth, int gridHeight, TileConfig config)
{
    for (int ty = 0; ty < gridHeight; ty += config.TileSize - config.Overlap)
    for (int tx = 0; tx < gridWidth; tx += config.TileSize - config.Overlap)
    {
        var tileJob = CreateTileJob(tx, ty, config.TileSize);
        await _scheduler.ExecuteAsync(tileJob);
    }
}
```

### 7.2 Batch Execution

Run multiple independent jobs in parallel:

```csharp
// Good: batch independent jobs
var jobs = new List<IGpuJob>
{
    new ClimateJob { ... },      // Temperature update
    new ErosionJob { ... },       // Erosion pass (reads different buffers)
};
await _scheduler.ExecuteBatchAsync(jobs);

// Bad: sequential when could be parallel
await _scheduler.ExecuteAsync(climateJob);
await _scheduler.ExecuteAsync(erosionJob);
```

### 7.3 Async Readback

For stats collection, use async readback to avoid stalls:

```csharp
// Queue readback after job
var job = new ErosionJob { ... };
await _scheduler.ExecuteAsync(job);

// Async readback - continues CPU work while waiting
var statsTask = _aggregator.ComputeStatsAsync(job.OutputBuffers[0].BufferId);

// Do other CPU work...
ProcessOtherEntities();

// Await when actually needed
var stats = await statsTask;
EmitEvent(new ErosionEpochSummary { Stats = stats });
```

---

## 8. Event Emission

### 8.1 Summary Events (Not Per-Cell)

GPU jobs emit **summary events** that capture intent and outcome:

```csharp
// GOOD: Summary event
public record ErosionEpochSummary : IEventPayload
{
    public long Tick { get; init; }
    public int Iterations { get; init; }
    public float TotalMaterialMoved { get; init; }
    public float MaxElevationDelta { get; init; }
    public float MeanElevationChange { get; init; }
    public IReadOnlyList<string> AffectedRegionIds { get; init; }
    public uint Seed { get; init; }
}

// BAD: Per-cell events (millions per epoch!)
public record CellErosionEvent { string CellId; float Delta; }
```

### 8.2 Region Change Detection

To identify which **regions** (RFC-008) changed:

```csharp
public async Task<IReadOnlyList<string>> DetectChangedRegionsAsync(
    int beforeHeightfield,
    int afterHeightfield,
    IRegionTopologyView regionView,
    float threshold = 0.1f)
{
    // 1. GPU: compute per-cell delta
    var deltaBuffer = await _gpu.ComputeDeltaAsync(beforeHeightfield, afterHeightfield);

    // 2. GPU: per-region max delta (reduction per region)
    var regionDeltas = await _aggregator.ComputeRegionMaxDeltasAsync(
        deltaBuffer,
        await regionView.GetRegionMaskBufferIdAsync());

    // 3. CPU: filter by threshold
    return regionDeltas
        .Where(kv => kv.Value > threshold)
        .Select(kv => kv.Key)
        .ToList();
}
```

### 8.3 Replay Verification

Events include seeds to verify replay produces same results:

```csharp
[Fact]
public async Task ErosionReplay_ProducesSameHeightfield()
{
    var seed = 42u;

    // Run once
    var result1 = await RunErosion(seed, iterations: 100);
    var stats1 = await _aggregator.ComputeStatsAsync(result1.HeightfieldBuffer);

    // Run again with same seed
    var result2 = await RunErosion(seed, iterations: 100);
    var stats2 = await _aggregator.ComputeStatsAsync(result2.HeightfieldBuffer);

    // Same results
    Assert.Equal(stats1.Mean, stats2.Mean, precision: 6);
    Assert.Equal(stats1.Min, stats2.Min, precision: 6);
    Assert.Equal(stats1.Max, stats2.Max, precision: 6);
}
```

---

## 9. Integration with RFC-012 (ECS Multi-World)

### 9.1 Physical World Systems

Physical World systems orchestrate GPU jobs and **return events** (per RFC-012's design: systems don't emit directly, the orchestrator handles persistence):

```csharp
public class ErosionSystem : IPhysicalWorldSystem
{
    private readonly IGpuJobScheduler _gpu;
    private readonly IBufferManager _buffers;

    /// <summary>
    /// Executes erosion and returns events for the orchestrator to persist.
    /// Systems must not write to event store directly (RFC-012 §3.2).
    /// </summary>
    public async Task<IReadOnlyList<WorldEvent>> UpdateAsync(PhysicalWorldContext ctx, CancellationToken ct)
    {
        // Build job from ECS state
        var heightfieldRef = ctx.GetSingletonComponent<HeightFieldRef>();

        var job = new ErosionJob
        {
            HeightfieldBufferId = heightfieldRef.BufferIndex,
            WaterMapBufferId = _buffers.GetOrAllocate("water_map"),
            SedimentMapBufferId = _buffers.GetOrAllocate("sediment_map"),
            Iterations = ctx.Config.ErosionIterationsPerEpoch,
            RainRate = ctx.Config.RainRate,
            Evaporation = ctx.Config.Evaporation,
            Seed = ComputeJobSeed(ctx.WorldSeed, ctx.Tick, "Erosion")
        };

        // Execute GPU job
        var result = await _gpu.ExecuteAsync(job, ct);

        // Build summary event (return to orchestrator, don't persist here)
        var affectedRegions = await DetectChangedRegionsAsync(job, ct);
        var summaryEvent = new WorldEvent
        {
            Tick = ctx.Tick,
            EventType = "ErosionEpochSummary",
            DomainLayer = "Geology",
            Payload = new ErosionEpochSummary
            {
                Tick = ctx.Tick,
                Iterations = job.Iterations,
                TotalMaterialMoved = result.Stats.CustomMetrics["total_moved"],
                AffectedRegionIds = affectedRegions,
                Seed = job.Seed
            }
        };

        return new[] { summaryEvent };
    }
}
```

### 9.2 Headless vs Visualized

The GPU layer works identically whether running headless or with Avalonia (RFC-014):

```csharp
// Headless (tests, CI)
var gpu = new WebGpuJobScheduler(headless: true);

// Visualized (Avalonia host)
var gpu = new WebGpuJobScheduler(headless: false, surface: avaloniaSwapChain);

// Both expose same interface
IGpuJobScheduler scheduler = gpu;
```

---

## 10. Error Handling

### 10.1 GPU Errors

```csharp
public abstract record GpuError(string Message);

public record DeviceLostError(string Message, string Reason) : GpuError(Message);
public record OutOfMemoryError(string Message, long RequestedBytes) : GpuError(Message);
public record ShaderCompilationError(string Message, string ShaderName, string Details) : GpuError(Message);
public record ValidationError(string Message, string Details) : GpuError(Message);

public interface IGpuJobScheduler
{
    event Action<GpuError>? OnError;

    // Result includes success flag
    Task<GpuJobResult> ExecuteAsync(IGpuJob job, CancellationToken ct = default);
}
```

### 10.2 Fallback to CPU

For critical paths, implement CPU fallback (note: still returns events per RFC-012):

```csharp
public class ErosionSystem : IPhysicalWorldSystem
{
    private readonly IGpuJobScheduler _gpu;
    private readonly ICpuErosion _cpuFallback;

    public async Task<IReadOnlyList<WorldEvent>> UpdateAsync(PhysicalWorldContext ctx, CancellationToken ct)
    {
        if (_gpu.IsAvailable)
        {
            return await RunGpuErosionAsync(ctx, ct);
        }
        else
        {
            _logger.LogWarning("GPU unavailable, falling back to CPU erosion");
            return await _cpuFallback.RunAsync(ctx, ct);
        }
    }
}
```

**Determinism Policy:**

| Path         | Determinism   | Use Case                           |
| ------------ | ------------- | ---------------------------------- |
| GPU          | **Canonical** | Production runs, hash verification |
| CPU Fallback | Best-effort   | Dev/test when GPU unavailable      |

- Only the GPU path is considered **canonical** for determinism and hash-chain verification
- CPU fallback may produce slightly different floating-point results
- Events are still produced from CPU fallback, but hash equality across machines is only guaranteed with GPU
- For replay verification, GPU availability must match the original run

### 10.3 Failure Semantics

When a GPU job fails, the Physical World must decide how to proceed:

| Failure Mode                | Response                      | Event Emitted     |
| --------------------------- | ----------------------------- | ----------------- |
| Transient (device busy)     | Retry up to 3 times           | None if succeeds  |
| Recoverable (out of memory) | Fall back to CPU if available | `GpuFallbackUsed` |
| Fatal (device lost)         | Abort simulation cycle        | `SimulationError` |
| Shader error                | Abort simulation cycle        | `SimulationError` |

```csharp
public record GpuFallbackUsed(string JobType, string Reason) : IEventPayload;
public record SimulationError(string Phase, string ErrorType, string Message) : IEventPayload;
```

**Orchestrator behavior:**

- On `SimulationError`, the orchestrator stops the current cycle and returns partial events
- Downstream worlds (Eco, Socio-Cultural) do not run if Physical failed
- The error event is recorded for debugging and replay analysis

### 10.4 Shader Versioning

Shader changes that affect output must be coordinated with event schema versions (RFC-011):

- If a shader change alters the **statistical output** (e.g., different erosion algorithm), bump the event schema version for affected event types
- Old worlds can be replayed with old shader versions if strict reproducibility is required
- For "visual-only" changes (optimization, same results), no schema bump needed

```csharp
// Event includes shader version for debugging
public record ErosionEpochSummary : IEventPayload
{
    public int ShaderVersion { get; init; } = 1;
    // ... other fields
}
```

---

## 11. Open Questions

1. **Multi-GPU**: Support for multi-GPU systems? (Future RFC)
2. **Shader Hot-Reload**: Live shader editing during development?
3. **Profiling**: Integration with GPU profiling tools (PIX, RenderDoc)?
4. **Web Deployment**: WASM + WebGPU browser target timeline?
5. **Memory Budget**: How to handle worlds that exceed GPU memory?

---

## 12. Related RFCs

| RFC     | Relationship                                     |
| ------- | ------------------------------------------------ |
| RFC-001 | Architecture overview mentioning WebGPU          |
| RFC-002 | Event store where GPU job summaries are recorded |
| RFC-005 | Traceable geology (tectonics, erosion) uses GPU  |
| RFC-012 | Physical World ECS orchestrates GPU jobs         |
| RFC-014 | Avalonia may share GPU context for visualization |

---

## 13. Appendix: Job Type Reference

| Job Type     | Inputs                            | Outputs                  | Event Type                |
| ------------ | --------------------------------- | ------------------------ | ------------------------- |
| `Tectonics`  | Heightfield, PlateMap, Velocities | Heightfield              | `TectonicsEpochSummary`   |
| `Erosion`    | Heightfield, Water, Sediment      | All three                | `ErosionEpochSummary`     |
| `Climate`    | Temp, Moisture, Pressure, Height  | Temp, Moisture, Pressure | `ClimateStepSummary`      |
| `Hydrology`  | Heightfield, Water                | RiverMap, LakeMap        | `HydrologyUpdateSummary`  |
| `Vegetation` | Moisture, Temp, Heightfield       | VegetationDensity        | `VegetationGrowthSummary` |

---

## 14. Appendix: Buffer Layout Reference

### 14.1 Heightfield Buffer

```
Layout: float[width × height]
Index: y * width + x
Value: elevation in meters
Range: -10000.0 (ocean trench) to +10000.0 (mountain peak)
```

**External Initialization**:

Heightfield buffers may be initialized from either:

- **Procedural tectonics jobs** (`TectonicsJob`) – heightfield generated by GPU simulation.
- **External heightfield data** (e.g., DEM tiles, SRTM, PaleoDEM) uploaded by CPU code prior to running GPU jobs.

The buffer manager (`IBufferManager`) is responsible for uploading raw external height data into GPU buffers **before** any GPU job is executed:

```csharp
// Example: Loading external DEM into GPU buffer
var sizeBytes = width * height * sizeof(float);
var bufferId = bufferManager.AllocateBuffer(sizeBytes, BufferUsage.Storage);

// externalHeightBytes contains float[] data converted to canonical units (meters)
await bufferManager.UploadAsync(bufferId, externalHeightBytes, ct);

// Bind to ECS component
var heightFieldRef = new HeightFieldRef(bufferId);
```

After upload, GPU jobs like `TectonicsJob` and `ErosionJob` may treat the external heightfield as their initial state, subject to the `TerrainSource` semantics in RFC-005 §2.2:

- **`ExternalHeightfieldSeeded`**: GPU jobs can modify elevation (erosion, tectonics operate normally).
- **`ExternalHeightfieldFixed`**: GPU jobs **must not** modify elevation; they may read elevation for climate/hydrology simulation but skip elevation writes.

```csharp
// In ErosionSystem - respect terrain source
public async Task<IReadOnlyList<WorldEvent>> StepAsync(CancellationToken ct)
{
    var terrainSource = _config.TerrainSource;

    if (terrainSource == "ExternalHeightfieldFixed")
    {
        // Skip erosion that would modify elevation
        // Still emit summary event for traceability
        return new[] { CreateErosionSkippedSummary() };
    }

    // Normal erosion processing
    var job = BuildErosionJob();
    var result = await _scheduler.ExecuteAsync(job, ct);
    return new[] { CreateErosionSummaryEvent(result) };
}
```

### 14.2 Climate Buffers

```
Temperature Buffer: float[width × height]
  Value: Celsius, range -50.0 to +50.0

Moisture Buffer: float[width × height]
  Value: 0.0 (desert) to 1.0 (rainforest)

Pressure Buffer: float[width × height]
  Value: normalized, 0.0 (low) to 1.0 (high)
```

### 14.3 Region Mask Buffer

```
Layout: uint[width × height]
Value: region ID encoded as uint
Used for: per-region aggregation
```
