# RFC-009: World State Materialization & Snapshots

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Depends On: RFC-001, RFC-002, RFC-004, RFC-008, RFC-010, RFC-011

---

## 1. Overview

Event sourcing (RFC-002) stores **events**, not current state. This RFC defines how to **materialize** current world state from events, and how to create/restore **snapshots** for efficient reconstruction.

Key concepts:

1. **Materialization** - Projecting events into current-state views
2. **Snapshots** - Periodic full-state captures for fast reconstruction
3. **Time Travel** - Reconstructing world state at any historical tick
4. **Incremental Updates** - Efficient state updates as new events arrive

---

## 2. The Problem

### 2.1 Event Sourcing Trade-offs

| Aspect        | Benefit                 | Challenge                       |
| ------------- | ----------------------- | ------------------------------- |
| **History**   | Complete audit trail    | Replay can be slow              |
| **Integrity** | Hash-chain verification | Current state not stored        |
| **Debugging** | Full replay capability  | Queries need materialized views |
| **Storage**   | Append-only, simple     | State reconstruction overhead   |

### 2.2 Query Patterns Requiring Materialization

Most user queries need **current state**, not events:

- "What is the current population of Rivendell?"
- "Which cultures border the Mountain Kingdom?"
- "Show all living species in the Tropical biome"
- "What languages are spoken in this region?"

These require **materialized views** derived from events.

---

## 3. Materialization Architecture

### 3.1 Projection Pattern

```
Events (append-only)          Projectors              Materialized Views
┌──────────────────┐                                 ┌──────────────────┐
│ SettlementFounded│──┐                              │ settlements      │
│ PopulationGrowth │  │    ┌─────────────────┐      │ (current state)  │
│ PopulationDecline│  ├───►│ SettlementProj. │─────►│                  │
│ SettlementDestroy│──┘    └─────────────────┘      └──────────────────┘
└──────────────────┘
                                                     ┌──────────────────┐
┌──────────────────┐       ┌─────────────────┐      │ species          │
│ Speciation       │──┬───►│ SpeciesProj.    │─────►│ (current state)  │
│ Extinction       │──┘    └─────────────────┘      └──────────────────┘
└──────────────────┘
```

### 3.2 Projector Interface

```csharp
/// <summary>
/// A projector transforms events into materialized state.
/// </summary>
public interface IEventProjector
{
    /// <summary>
    /// The event types this projector handles.
    /// </summary>
    IReadOnlySet<string> HandledEventTypes { get; }

    /// <summary>
    /// The domain layer this projector operates on.
    /// </summary>
    string DomainLayer { get; }

    /// <summary>
    /// Apply an event to update materialized state.
    /// </summary>
    Task ApplyAsync(WorldEvent evt, IProjectionContext context, CancellationToken ct = default);

    /// <summary>
    /// Rebuild all state from a sequence of events.
    /// </summary>
    Task RebuildAsync(IAsyncEnumerable<WorldEvent> events, CancellationToken ct = default);
}

/// <summary>
/// Context for projection operations.
/// </summary>
public interface IProjectionContext
{
    string WorldId { get; }
    CanonicalTick CurrentTick { get; }

    // State access
    Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default);
    Task UpsertAsync<T>(string collection, T document, CancellationToken ct = default);
    Task DeleteAsync(string collection, string id, CancellationToken ct = default);
}
```

### 3.3 Example: Settlement Projector

```csharp
public class SettlementProjector : IEventProjector
{
    public IReadOnlySet<string> HandledEventTypes => new HashSet<string>
    {
        "SettlementFounded",
        "PopulationGrowth",
        "PopulationDecline",
        "SettlementDestroyed",
        "SettlementRebuilt"
    };

    public string DomainLayer => "Settlement";

    public async Task ApplyAsync(WorldEvent evt, IProjectionContext ctx, CancellationToken ct)
    {
        switch (evt.EventType)
        {
            case "SettlementFounded":
                await HandleFoundedAsync(evt, ctx, ct);
                break;
            case "PopulationGrowth":
            case "PopulationDecline":
                await HandlePopulationChangeAsync(evt, ctx, ct);
                break;
            case "SettlementDestroyed":
                await HandleDestroyedAsync(evt, ctx, ct);
                break;
            case "SettlementRebuilt":
                await HandleRebuiltAsync(evt, ctx, ct);
                break;
        }
    }

    private async Task HandleFoundedAsync(WorldEvent evt, IProjectionContext ctx, CancellationToken ct)
    {
        var payload = evt.Payload.Deserialize<SettlementFoundedPayload>();

        var settlement = new Settlement
        {
            Id = evt.EntityId,
            Name = payload.Name,
            RegionId = payload.RegionId,
            CultureId = payload.FounderCultureId,
            Population = payload.InitialPopulation,
            FoundedTick = evt.Tick,
            Status = SettlementStatus.Active
        };

        await ctx.UpsertAsync("settlements", settlement, ct);
    }

    private async Task HandlePopulationChangeAsync(WorldEvent evt, IProjectionContext ctx, CancellationToken ct)
    {
        var settlement = await ctx.GetAsync<Settlement>("settlements", evt.EntityId, ct);
        if (settlement == null) return;

        var payload = evt.Payload.Deserialize<PopulationChangePayload>();
        settlement = settlement with { Population = payload.NewPopulation };

        await ctx.UpsertAsync("settlements", settlement, ct);
    }
}
```

---

## 4. Snapshot System

### 4.1 Snapshot Structure

```csharp
/// <summary>
/// A full snapshot of world state at a specific tick.
/// </summary>
public record WorldSnapshot
{
    public required string Id { get; init; }          // "snapshot_{worldId}_{tick}"
    public required string WorldId { get; init; }
    public required CanonicalTick Tick { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    // Hash chain reference
    // World-level hash reported by the event store when the snapshot was created.
    // This is typically the Merkle-style root over all domain chain heads as of
    // snapshot creation time, matching IEventStore.ComputeWorldHashAsync.
    public required string LastEventHash { get; init; }

    // Cumulative event count from genesis up to and including this snapshot's tick.
    // Implementations may compute this as: baselineSnapshot.EventCount + EventsReplayed
    // where baselineSnapshot is the nearest prior snapshot (or zero when none exists).
    public required int EventCount { get; init; }

    // State checksums for verification
    public required Dictionary<string, string> CollectionHashes { get; init; }

    // Metadata
    public required SnapshotType Type { get; init; }
    public required long CompressedSizeBytes { get; init; }
}

public enum SnapshotType
{
    Full,           // All collections, all documents
    Incremental,    // Changes since last snapshot
    LayerSpecific   // Single domain layer only
}
```

### 4.2 Snapshot Storage

Snapshots are stored separately from event log:

```csharp
public interface ISnapshotStore
{
    /// <summary>
    /// Save a full world snapshot.
    /// </summary>
    Task SaveSnapshotAsync(
        string worldId,
        CanonicalTick tick,
        Stream compressedState,
        CancellationToken ct = default);

    /// <summary>
    /// Get the nearest snapshot at or before a tick.
    /// </summary>
    Task<WorldSnapshot?> GetNearestSnapshotAsync(
        string worldId,
        CanonicalTick targetTick,
        CancellationToken ct = default);

    /// <summary>
    /// Load snapshot state into a stream.
    /// </summary>
    Task<Stream> LoadSnapshotAsync(
        string snapshotId,
        CancellationToken ct = default);

    /// <summary>
    /// List all snapshots for a world.
    /// </summary>
    Task<IReadOnlyList<WorldSnapshot>> ListSnapshotsAsync(
        string worldId,
        CancellationToken ct = default);
}
```

### 4.3 Snapshot Contents

A full snapshot includes all materialized collections:

```json
{
  "snapshotId": "snapshot_world001_10000000",
  "worldId": "world001",
  "tick": 10000000,
  "createdAt": "2024-12-01T10:00:00Z",
  "lastEventHash": "abc123...",
  "eventCount": 45678,
  "collections": {
    "regions": { "count": 1234, "hash": "..." },
    "species": { "count": 567, "hash": "..." },
    "languages": { "count": 89, "hash": "..." },
    "cultures": { "count": 45, "hash": "..." },
    "settlements": { "count": 234, "hash": "..." },
    "states": { "count": 12, "hash": "..." }
  }
}
```

### 4.4 Snapshot Strategy

```csharp
public interface ISnapshotPolicy
{
    /// <summary>
    /// Determine if a snapshot should be taken after this event.
    /// </summary>
    bool ShouldSnapshot(WorldEvent evt, SnapshotContext context);
}

public record SnapshotContext
{
    public required int EventsSinceLastSnapshot { get; init; }
    public required CanonicalTick LastSnapshotTick { get; init; }
    public required TimeSpan TimeSinceLastSnapshot { get; init; }
}

public class DefaultSnapshotPolicy : ISnapshotPolicy
{
    /// <summary>Take snapshot every N events</summary>
    public int EventInterval { get; init; } = 10000;

    /// <summary>Take snapshot every N ticks</summary>
    public long TickInterval { get; init; } = 1000000;

    /// <summary>Always snapshot on these event types</summary>
    public HashSet<string> ForceSnapshotEvents { get; init; } = new()
    {
        "EpochEnd",
        "PhaseTransition",
        "Cataclysm"
    };

    public bool ShouldSnapshot(WorldEvent evt, SnapshotContext ctx)
    {
        if (ForceSnapshotEvents.Contains(evt.EventType))
            return true;

        if (ctx.EventsSinceLastSnapshot >= EventInterval)
            return true;

        if (evt.Tick - ctx.LastSnapshotTick.Value >= TickInterval)
            return true;

        return false;
    }
}
```

---

## 5. Time Travel (State Reconstruction)

### 5.1 Reconstruction Flow

```
Target: Reconstruct world state at tick 7,500,000

1. Find nearest snapshot ≤ target tick
   └─► Found: snapshot at tick 7,000,000

2. Load snapshot into memory/temp collections
   └─► All collections restored to tick 7,000,000 state

3. Replay events from tick 7,000,001 to 7,500,000
   └─► Apply each event via projectors

4. Return reconstructed state
   └─► World as it was at tick 7,500,000
```

### 5.2 Reconstruction Service

```csharp
public interface IWorldStateReconstructor
{
    /// <summary>
    /// Reconstruct world state at a specific tick.
    /// </summary>
    Task<ReconstructedWorld> ReconstructAtTickAsync(
        string worldId,
        CanonicalTick targetTick,
        ReconstructionOptions? options = null,
        CancellationToken ct = default);

    /// <summary>
    /// Verify that current state matches replayed events.
    /// </summary>
    Task<VerificationResult> VerifyStateIntegrityAsync(
        string worldId,
        CancellationToken ct = default);
}

public record ReconstructionOptions
{
    /// <summary>Which layers to reconstruct (null = all)</summary>
    public HashSet<string>? Layers { get; init; }

    /// <summary>Whether to persist reconstructed state</summary>
    public bool Persist { get; init; } = false;

    /// <summary>Whether to verify hashes during reconstruction</summary>
    public bool VerifyHashes { get; init; } = true;
}

public record ReconstructedWorld
{
    public required string WorldId { get; init; }
    public required CanonicalTick Tick { get; init; }
    public required CanonicalTick SnapshotSourceTick { get; init; }
    public required int EventsReplayed { get; init; }
    public required TimeSpan ReconstructionTime { get; init; }
    public required IWorldStateReader State { get; init; }
}
```

### 5.3 State Reader Interface

```csharp
/// <summary>
/// Read-only access to world state (current or reconstructed).
/// </summary>
public interface IWorldStateReader
{
    CanonicalTick Tick { get; }

    // Entity access
    Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default);
    IAsyncEnumerable<T> QueryAsync<T>(string collection, string? filter = null, CancellationToken ct = default);

    // Layer-specific accessors
    IRegionReader Regions { get; }
    ISpeciesReader Species { get; }
    ILanguageReader Languages { get; }
    ICultureReader Cultures { get; }
    ISettlementReader Settlements { get; }
}
```

---

## 6. Incremental Updates

### 6.1 Live Projection

As events are appended, projectors update materialized state:

```csharp
public class LiveProjectionService
{
    private readonly IEventStore _events;
    private readonly IEnumerable<IEventProjector> _projectors;
    private readonly IProjectionContext _context;

    public async Task ProcessEventAsync(WorldEvent evt, CancellationToken ct)
    {
        foreach (var projector in _projectors)
        {
            if (projector.HandledEventTypes.Contains(evt.EventType))
            {
                await projector.ApplyAsync(evt, _context, ct);
            }
        }
    }

    /// <summary>
    /// Catch up from a specific tick (e.g., after restart).
    /// </summary>
    public async Task CatchUpFromAsync(
        string worldId,
        CanonicalTick fromTick,
        CancellationToken ct)
    {
        var events = _events.GetEventsAsync(worldId, fromTick: fromTick.Value);

        await foreach (var evt in events.WithCancellation(ct))
        {
            await ProcessEventAsync(evt, ct);
        }
    }
}
```

### 6.2 Projection Checkpoints

Track projection progress:

```csharp
public record ProjectionCheckpoint
{
    public required string ProjectorId { get; init; }
    public required string WorldId { get; init; }
    public required CanonicalTick LastProcessedTick { get; init; }
    public required string LastProcessedEventHash { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}
```

### 6.3 Projector Execution Order

Projectors must execute in layer dependency order (per RFC-010) to ensure consistency:

```
1. World       (Genesis, epochs)
2. Spatial     (Regions, boundaries)
3. Geology     (Plates, terrain)
4. Climate     (Temperature, rainfall)
5. Hydrology   (Rivers, lakes)
6. Species     (Organisms, populations)
7. Culture     (Cultures, traits)
8. Settlement  (Towns, cities)
9. Political   (States, borders)
10. Language   (Languages, scripts)
```

**Why order matters**: A `SettlementFounded` event references a `RegionId`. If the Region projector hasn't run yet, the settlement projector would fail to resolve the region.

```csharp
public class OrderedProjectionService
{
    private static readonly string[] LayerOrder =
    {
        "World", "Spatial", "Geology", "Climate", "Hydrology",
        "Species", "Culture", "Settlement", "Political", "Language"
    };

    public async Task ProjectEventAsync(WorldEvent evt, CancellationToken ct)
    {
        // Get projectors for this event, sorted by layer order
        var projectors = _projectors
            .Where(p => p.HandledEventTypes.Contains(evt.EventType))
            .OrderBy(p => Array.IndexOf(LayerOrder, p.DomainLayer));

        foreach (var projector in projectors)
        {
            await projector.ApplyAsync(evt, _context, ct);
        }
    }
}
```

---

## 7. Verification & Consistency

### 7.1 Hash Verification

```csharp
public interface IStateVerifier
{
    /// <summary>
    /// Compute hash of a collection's current state.
    /// </summary>
    Task<string> ComputeCollectionHashAsync(
        string worldId,
        string collection,
        CancellationToken ct = default);

    /// <summary>
    /// Verify that replaying events produces the same state hash.
    /// </summary>
    Task<VerificationResult> VerifyReplayConsistencyAsync(
        string worldId,
        CanonicalTick tick,
        Dictionary<string, string> expectedHashes,
        CancellationToken ct = default);
}
```

### 7.2 Consistency Checks

```csharp
public class ConsistencyChecker
{
    /// <summary>
    /// Run consistency checks between events and materialized state.
    /// </summary>
    public async Task<ConsistencyReport> CheckAsync(string worldId, CancellationToken ct)
    {
        var report = new ConsistencyReport();

        // Check: All referenced entities exist
        await CheckEntityReferencesAsync(worldId, report, ct);

        // Check: Population sums match
        await CheckPopulationConsistencyAsync(worldId, report, ct);

        // Check: Region hierarchies are valid
        await CheckRegionHierarchyAsync(worldId, report, ct);

        // Check: Event chain is unbroken
        await CheckEventChainAsync(worldId, report, ct);

        return report;
    }
}

public record VerificationResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}

public record ConsistencyReport
{
    public bool IsConsistent => Errors.Count == 0;
    public List<ConsistencyError> Errors { get; } = new();
    public List<ConsistencyWarning> Warnings { get; } = new();
}
```

---

## 8. Performance Optimization

### 8.1 Batch Processing

```csharp
public interface IBatchProjector
{
    /// <summary>
    /// Process events in batches for better performance.
    /// </summary>
    Task ApplyBatchAsync(
        IReadOnlyList<WorldEvent> events,
        IProjectionContext context,
        CancellationToken ct = default);
}
```

### 8.2 Parallel Projection

Independent layers can be projected in parallel:

```csharp
public class ParallelProjectionService
{
    public async Task ProjectInParallelAsync(
        IReadOnlyList<WorldEvent> events,
        CancellationToken ct)
    {
        // Group by domain layer
        var byLayer = events.GroupBy(e => e.DomainLayer);

        // Project each layer in parallel
        var tasks = byLayer.Select(group =>
            ProjectLayerAsync(group.Key, group.ToList(), ct));

        await Task.WhenAll(tasks);
    }
}
```

### 8.3 Compression

Snapshots are compressed for storage:

```csharp
public class SnapshotCompressor
{
    public async Task<Stream> CompressAsync(IWorldStateReader state, CancellationToken ct)
    {
        var output = new MemoryStream();
        await using var brotli = new BrotliStream(output, CompressionLevel.Optimal);

        // Serialize state to compressed stream
        await SerializeStateAsync(state, brotli, ct);

        output.Position = 0;
        return output;
    }

    public async Task DecompressIntoAsync(
        Stream compressed,
        IProjectionContext context,
        CancellationToken ct)
    {
        await using var brotli = new BrotliStream(compressed, CompressionMode.Decompress);
        await DeserializeStateAsync(brotli, context, ct);
    }
}
```

---

## 9. API Examples

### 9.1 Get Current State

```csharp
// Get current state of a settlement
var settlement = await stateReader.GetAsync<Settlement>("settlements", "settlement_rivendell");

// Query all living species in a biome
var species = stateReader.Species.QueryAsync(
    filter: "status == 'Extant' AND biomeAdaptations ANY == 'Tropical'"
);
```

### 9.2 Time Travel Query

```csharp
// What was the population 1 million ticks ago?
var reconstructor = serviceProvider.GetRequiredService<IWorldStateReconstructor>();
var pastWorld = await reconstructor.ReconstructAtTickAsync(
    "world001",
    new CanonicalTick(currentTick.Value - 1_000_000)
);

var pastSettlement = await pastWorld.State.GetAsync<Settlement>("settlements", "settlement_rivendell");
Console.WriteLine($"Population then: {pastSettlement?.Population}");
```

### 9.3 Create Snapshot

```csharp
// Manual snapshot creation
await snapshotService.CreateSnapshotAsync("world001", currentTick);

// List available snapshots
var snapshots = await snapshotStore.ListSnapshotsAsync("world001");
foreach (var snap in snapshots)
{
    Console.WriteLine($"Tick {snap.Tick}: {snap.EventCount} events, {snap.CompressedSizeBytes} bytes");
}
```

---

## 10. Summary

RFC-009 establishes:

1. **Materialization** - Projectors transform events into current-state views
2. **Snapshots** - Periodic captures for fast reconstruction
3. **Time Travel** - Reconstruct state at any historical tick
4. **Verification** - Hash checks ensure consistency
5. **Performance** - Batching, parallelism, compression

This enables the "traceable world" vision: complete history via events, fast queries via materialized views, and time travel via snapshots.

---

## Appendix A: Related RFCs

| RFC     | Relationship                                      |
| ------- | ------------------------------------------------- |
| RFC-001 | Architecture overview                             |
| RFC-002 | Event sourcing foundation                         |
| RFC-004 | CanonicalTick time model for ticks and snapshots  |
| RFC-008 | Region state materialization                      |
| RFC-010 | Cross-layer causality affects projection order    |
| RFC-011 | Schema versioning affects projector compatibility |
