# RFC-020: World Creation Pipeline

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-03

## Depends On: RFC-001, RFC-002, RFC-004, RFC-005, RFC-008, RFC-012, RFC-015, RFC-018

---

## 1. Overview

Multiple RFCs describe **what** gets created (events, regions, species, languages) but no RFC describes **how** to create a new world from scratch. This RFC defines the **World Creation Pipeline**:

1. **Configuration** - World parameters and scale
2. **Genesis** - Initial event and hash chain
3. **Spatial Bootstrap** - Region graph initialization
4. **Physical Bootstrap** - Terrain/heightfield setup
5. **Primordial Bootstrap** - Initial language vocabulary
6. **Species Seeds** - Initial lifeforms
7. **Culture Seeds** - Initial sentient populations
8. **Validation** - Verify world is ready for simulation

---

## 2. The Problem

### 2.1 Missing Orchestration

Current RFCs describe individual components:

| RFC     | Describes                                |
| ------- | ---------------------------------------- |
| RFC-002 | Event sourcing (but not first event)     |
| RFC-004 | Canonical units (but not default values) |
| RFC-005 | Geology (but not initial terrain)        |
| RFC-008 | Regions (but not initial graph)          |
| RFC-015 | Terrain keyframes (but not bootstrap)    |

**Missing**: How to wire these together for a new world.

### 2.2 Questions Without Answers

- How do we instantiate the region graph?
- What's the first event (`Genesis`)?
- How do we seed primordial vocabulary?
- How do terrain keyframes interact with genesis?
- When do cultures/species appear?
- How do we validate the world is simulation-ready?

---

## 3. World Creation Pipeline

### 3.1 Pipeline Overview

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                        WORLD CREATION PIPELINE                               │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  1. CONFIGURATION                                                            │
│     ├─ WorldMetadata (name, seed, scale)                                     │
│     ├─ TerrainConfig (source type, keyframes)                                │
│     └─ SimulationConfig (phases, tick rates)                                 │
│                          │                                                   │
│                          ▼                                                   │
│  2. GENESIS EVENT                                                            │
│     ├─ Create world document                                                 │
│     ├─ Emit Genesis event (tick 0)                                           │
│     └─ Initialize hash chain                                                 │
│                          │                                                   │
│                          ▼                                                   │
│  3. SPATIAL BOOTSTRAP                                                        │
│     ├─ Generate L0 regions (plates)                                          │
│     ├─ Emit RegionFormed events                                              │
│     └─ Build adjacency graph                                                 │
│                          │                                                   │
│                          ▼                                                   │
│  4. PHYSICAL BOOTSTRAP                                                       │
│     ├─ Initialize heightfield (procedural or external)                       │
│     ├─ Register terrain keyframes (if applicable)                            │
│     └─ Emit TerrainSourceSet event                                           │
│                          │                                                   │
│                          ▼                                                   │
│  5. PRIMORDIAL BOOTSTRAP                                                     │
│     ├─ Generate primordial lexemes                                           │
│     ├─ Emit PrimordialVocabularyCreated event                                │
│     └─ Create primordial_lexemes collection                                  │
│                          │                                                   │
│                          ▼                                                   │
│  6. SPECIES SEEDS (Optional - after geological phase)                        │
│     ├─ Create initial species                                                │
│     └─ Emit Speciation events                                                │
│                          │                                                   │
│                          ▼                                                   │
│  7. CULTURE SEEDS (Optional - after biological phase)                        │
│     ├─ Create initial cultures                                               │
│     ├─ Create initial settlements                                            │
│     └─ Emit CultureFounded, SettlementFounded events                         │
│                          │                                                   │
│                          ▼                                                   │
│  8. VALIDATION                                                               │
│     ├─ Verify hash chain integrity                                           │
│     ├─ Verify region graph connectivity                                      │
│     ├─ Verify heightfield initialization                                     │
│     └─ Emit WorldReady event                                                 │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

### 3.2 Pipeline Interface

```csharp
/// <summary>
/// Orchestrates world creation from configuration to simulation-ready state.
/// </summary>
public interface IWorldCreationPipeline
{
    /// <summary>
    /// Create a new world from configuration.
    /// </summary>
    Task<WorldCreationResult> CreateWorldAsync(
        WorldCreationConfig config,
        CancellationToken ct = default);

    /// <summary>
    /// Validate an existing world is simulation-ready.
    /// </summary>
    Task<WorldValidationResult> ValidateWorldAsync(
        string worldId,
        CancellationToken ct = default);
}

/// <summary>
/// Result of world creation.
/// </summary>
public record WorldCreationResult
{
    public required string WorldId { get; init; }
    public required bool Success { get; init; }
    public required long GenesisEventCount { get; init; }
    public required long TotalEventCount { get; init; }
    public required TimeSpan Duration { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Per-stage results for debugging/logging.
    /// </summary>
    public IReadOnlyDictionary<string, StageResult> StageResults { get; init; }
        = new Dictionary<string, StageResult>();
}

/// <summary>
/// Result of a single pipeline stage.
/// </summary>
public record StageResult
{
    public required string StageName { get; init; }
    public required bool Success { get; init; }
    public required TimeSpan Duration { get; init; }
    public int EventsEmitted { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}
```

### 3.3 Error Handling Strategy

The pipeline uses **aggregated error reporting** with configurable behavior:

```csharp
public enum PipelineErrorBehavior
{
    /// <summary>Stop on first error, rollback partial state.</summary>
    FailFast,

    /// <summary>Continue through all stages, collect all errors.</summary>
    CollectAll,

    /// <summary>Skip failed optional stages, fail on required stages.</summary>
    SkipOptional
}
```

**Stage classification**:

| Stage                | Required? | Behavior on Failure                             |
| -------------------- | --------- | ----------------------------------------------- |
| Genesis              | Yes       | Pipeline fails                                  |
| Spatial Bootstrap    | Yes       | Pipeline fails                                  |
| Physical Bootstrap   | Yes       | Pipeline fails                                  |
| Primordial Bootstrap | Yes       | Pipeline fails                                  |
| Species Seeds        | No        | Warning, continue                               |
| Culture Seeds        | No        | Warning, continue                               |
| Validation           | Yes       | Pipeline fails (but all errors collected first) |

### 3.4 Pipeline Extensibility

> **Future consideration**: A step registry pattern would allow games to:
>
> - Override default stages with custom implementations
> - Skip stages entirely (e.g., skip culture for geological-only worlds)
> - Insert custom stages between standard ones
>
> For now, the pipeline is fixed-sequence. Extensibility can be added when use cases emerge.

---

## 4. Stage 1: Configuration

### 4.1 WorldCreationConfig

```csharp
/// <summary>
/// Complete configuration for world creation.
/// </summary>
public record WorldCreationConfig
{
    // ─────────────────────────────────────────────────────────
    // IDENTITY
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Human-readable world name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// World description/notes.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Random seed for deterministic generation.
    /// </summary>
    public required long Seed { get; init; }

    // ─────────────────────────────────────────────────────────
    // SCALE & SPATIAL
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Canonical scale configuration (defaults to Earth-like).
    /// </summary>
    public CanonicalScale Scale { get; init; } = WorldScalePresets.EarthLike;

    /// <summary>
    /// Number of L0 regions (tectonic plates).
    /// </summary>
    public int PlateCount { get; init; } = 8;

    /// <summary>
    /// L1 subdivision count per plate.
    /// </summary>
    public int RealmsPerPlate { get; init; } = 10;

    // ─────────────────────────────────────────────────────────
    // TERRAIN
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Terrain source configuration.
    /// </summary>
    public required TerrainConfig Terrain { get; init; }

    // ─────────────────────────────────────────────────────────
    // PRIMORDIAL LANGUAGE
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Number of primordial lexemes to generate.
    /// </summary>
    public int PrimordialLexemeCount { get; init; } = 500;

    // ─────────────────────────────────────────────────────────
    // SIMULATION
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Initial simulation phase.
    /// </summary>
    public SimulationPhase InitialPhase { get; init; } = SimulationPhase.Geological;

    /// <summary>
    /// Whether to run geological simulation during creation.
    /// </summary>
    public bool RunGeologicalBootstrap { get; init; } = true;

    /// <summary>
    /// Ticks to run geological simulation (if RunGeologicalBootstrap).
    /// </summary>
    public long GeologicalBootstrapTicks { get; init; } = 1000;
}
```

### 4.2 Configuration Presets

```csharp
/// <summary>
/// Pre-built world configuration presets.
/// </summary>
public static class WorldPresets
{
    /// <summary>
    /// Earth-like world with procedural terrain.
    /// </summary>
    public static WorldCreationConfig EarthLike(string name, long seed) => new()
    {
        Name = name,
        Seed = seed,
        Scale = WorldScalePresets.EarthLike,
        PlateCount = 8,
        RealmsPerPlate = 12,
        Terrain = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics
        },
        PrimordialLexemeCount = 500,
        InitialPhase = SimulationPhase.Geological,
        RunGeologicalBootstrap = true,
        GeologicalBootstrapTicks = 1000
    };

    /// <summary>
    /// Small fantasy world for quick testing.
    /// </summary>
    public static WorldCreationConfig SmallFantasy(string name, long seed) => new()
    {
        Name = name,
        Seed = seed,
        Scale = WorldScalePresets.SmallWorld,
        PlateCount = 4,
        RealmsPerPlate = 5,
        Terrain = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics
        },
        PrimordialLexemeCount = 200,
        InitialPhase = SimulationPhase.Geological,
        RunGeologicalBootstrap = true,
        GeologicalBootstrapTicks = 100
    };

    /// <summary>
    /// Real Earth terrain from DEM.
    /// </summary>
    public static WorldCreationConfig RealEarth(string name, long seed, string demSourceId) => new()
    {
        Name = name,
        Seed = seed,
        Scale = WorldScalePresets.EarthLike,
        PlateCount = 15, // Earth-like plate count
        RealmsPerPlate = 20,
        Terrain = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ExternalHeightfieldFixed,
            ExternalSourceId = demSourceId,
            ExternalSourceVersion = "1.0"
        },
        PrimordialLexemeCount = 500,
        InitialPhase = SimulationPhase.Cultural, // Skip geology
        RunGeologicalBootstrap = false
    };

    /// <summary>
    /// Paleo-Earth with terrain keyframes.
    /// </summary>
    public static WorldCreationConfig PaleoEarth(
        string name,
        long seed,
        List<TerrainKeyframe> keyframes) => new()
    {
        Name = name,
        Seed = seed,
        Scale = WorldScalePresets.EarthLike,
        PlateCount = 8,
        RealmsPerPlate = 15,
        Terrain = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ExternalKeyframed,
            Keyframes = keyframes,
            ExtrapolationMode = TerrainExtrapolationMode.FreeTectonics
        },
        PrimordialLexemeCount = 500,
        InitialPhase = SimulationPhase.Geological,
        RunGeologicalBootstrap = true,
        GeologicalBootstrapTicks = 500
    };
}
```

---

## 5. Stage 2: Genesis Event

### 5.1 Genesis Event Structure

```csharp
/// <summary>
/// The first event in any world's history.
/// </summary>
public record GenesisEventPayload
{
    public required long Seed { get; init; }
    public required string WorldName { get; init; }
    public required CanonicalScale CanonicalScale { get; init; }
    public required TerrainSourceKind TerrainSource { get; init; }
    public required int PlateCount { get; init; }
    public required int PrimordialLexemeCount { get; init; }
    public required SimulationPhase InitialPhase { get; init; }
    public required Dictionary<string, object> AdditionalParams { get; init; }
}
```

### 5.2 Genesis Emitter

```csharp
/// <summary>
/// Creates the Genesis event and initializes world document.
/// </summary>
public class GenesisEmitter
{
    private readonly IEventStore _events;
    private readonly IWorldRepository _worlds;

    public async Task<string> EmitGenesisAsync(
        WorldCreationConfig config,
        CancellationToken ct)
    {
        // Generate world ID
        var worldId = $"world_{Guid.NewGuid():N}";

        // Create world document
        var world = new WorldDocument
        {
            Id = worldId,
            Name = config.Name,
            Description = config.Description,
            Seed = config.Seed,
            CanonicalScale = config.Scale,
            CreatedAt = DateTimeOffset.UtcNow,
            CurrentTick = 0
        };

        await _worlds.CreateAsync(world, ct);

        // Create Genesis event
        var genesisPayload = new GenesisEventPayload
        {
            Seed = config.Seed,
            WorldName = config.Name,
            CanonicalScale = config.Scale,
            TerrainSource = config.Terrain.TerrainSource,
            PlateCount = config.PlateCount,
            PrimordialLexemeCount = config.PrimordialLexemeCount,
            InitialPhase = config.InitialPhase,
            AdditionalParams = new()
        };

        // Emit Genesis (tick 0, null previous hash)
        await _events.AppendAsync(
            worldId: worldId,
            tick: 0,
            eventType: "Genesis",
            domainLayer: "World",
            entityType: "World",
            entityId: worldId,
            payload: JsonSerializer.SerializeToDocument(genesisPayload),
            previousHash: null,
            ct: ct);

        return worldId;
    }
}
```

---

## 6. Stage 3: Spatial Bootstrap

### 6.1 Region Graph Initialization

```csharp
/// <summary>
/// Initializes the L0 region graph (tectonic plates).
/// </summary>
public class SpatialBootstrapper
{
    private readonly IHierarchicalVoronoiSubdivider _subdivider;
    private readonly IRegionRepository _regions;
    private readonly IEventStore _events;

    public async Task<SpatialBootstrapResult> BootstrapAsync(
        string worldId,
        WorldCreationConfig config,
        CancellationToken ct)
    {
        var rng = new Random((int)config.Seed);

        // Generate L0 sites (plate centers)
        var sites = GeneratePoissonDiskSites(
            config.Scale.WorldExtent,
            config.PlateCount,
            rng);

        // Create L0 Voronoi tessellation
        var l0Cells = _subdivider.Tessellate(sites, config.Scale.WorldExtent);

        // Convert to Region entities
        var regions = new List<Region>();
        var tick = 1; // After genesis

        foreach (var cell in l0Cells)
        {
            var region = new Region
            {
                Id = RegionId.Create(worldId, cell.Index),
                WorldId = worldId,
                Level = 0,
                ParentId = null,
                ChildIds = new List<RegionId>(),
                NeighborIds = new List<RegionId>(),
                Site = cell.Site,
                Vertices = PolygonWinding.EnsureCounterClockwise(cell.Vertices).ToList(),
                Area = new CanonicalArea(ComputePolygonArea(cell.Vertices)),
                VoronoiCellIds = new List<int> { cell.Index },
                FormedTick = new CanonicalTick(tick),
                DissolvedTick = null,
                Status = RegionStatus.Active,
                Type = RegionType.TectonicPlate
            };

            regions.Add(region);

            // Emit RegionFormed event
            await _events.AppendAsync(
                worldId: worldId,
                tick: tick,
                eventType: "RegionFormed",
                domainLayer: "Spatial",
                entityType: "Region",
                entityId: region.Id.Value,
                payload: CreateRegionFormedPayload(region),
                ct: ct);
        }

        // Build adjacency graph
        foreach (var region in regions)
        {
            var neighbors = ComputeNeighbors(region, regions);
            region.NeighborIds.AddRange(neighbors);
        }

        // Persist regions
        await _regions.BulkInsertAsync(regions, ct);

        // Create border edges
        await CreateBorderEdgesAsync(worldId, regions, tick, ct);

        return new SpatialBootstrapResult
        {
            RegionCount = regions.Count,
            EdgeCount = regions.Sum(r => r.NeighborIds.Count) / 2
        };
    }

    private List<Point2> GeneratePoissonDiskSites(
        CanonicalExtent extent,
        int count,
        Random rng)
    {
        // Poisson disk sampling for even distribution
        var sites = new List<Point2>();
        var minDistance = Math.Min(extent.Width, extent.Height) / Math.Sqrt(count * 2);

        // Simplified: uniform random with rejection
        while (sites.Count < count)
        {
            var x = extent.MinX + rng.NextDouble() * extent.Width;
            var y = extent.MinY + rng.NextDouble() * extent.Height;
            var candidate = new Point2(x, y);

            if (sites.All(s => Distance(s, candidate) >= minDistance))
            {
                sites.Add(candidate);
            }
        }

        return sites;
    }
}
```

---

## 7. Stage 4: Physical Bootstrap

### 7.1 Terrain Initialization

```csharp
/// <summary>
/// Initializes the terrain heightfield.
/// </summary>
public class PhysicalBootstrapper
{
    private readonly IHeightfieldService _heightfield;
    private readonly ITerrainKeyframeService _keyframes;
    private readonly IEventStore _events;

    public async Task<PhysicalBootstrapResult> BootstrapAsync(
        string worldId,
        WorldCreationConfig config,
        IReadOnlyList<Region> regions,
        CancellationToken ct)
    {
        var tick = 2; // After spatial bootstrap

        switch (config.Terrain.TerrainSource)
        {
            case TerrainSourceKind.ProceduralTectonics:
                return await BootstrapProceduralAsync(worldId, config, regions, tick, ct);

            case TerrainSourceKind.ExternalHeightfieldFixed:
            case TerrainSourceKind.ExternalHeightfieldSeeded:
                return await BootstrapExternalAsync(worldId, config, regions, tick, ct);

            case TerrainSourceKind.ExternalKeyframed:
                return await BootstrapKeyframedAsync(worldId, config, regions, tick, ct);

            default:
                throw new ArgumentException($"Unknown terrain source: {config.Terrain.TerrainSource}");
        }
    }

    private async Task<PhysicalBootstrapResult> BootstrapProceduralAsync(
        string worldId,
        WorldCreationConfig config,
        IReadOnlyList<Region> regions,
        long tick,
        CancellationToken ct)
    {
        var rng = new Random((int)config.Seed + 1000);

        // Initialize heightfield with noise
        var heightfield = _heightfield.CreateEmpty(
            config.Scale.WorldExtent,
            resolution: 1024);

        // Apply continental/oceanic base heights
        foreach (var region in regions)
        {
            var isOceanic = rng.NextDouble() < 0.7; // 70% ocean
            var baseHeight = isOceanic
                ? rng.NextDouble() * -3.0 - 1.0 // -4 to -1 CLU
                : rng.NextDouble() * 0.5 + 0.1;  // 0.1 to 0.6 CLU

            _heightfield.FillRegion(heightfield, region, baseHeight);
        }

        // Add noise for terrain variation
        _heightfield.ApplyPerlinNoise(heightfield,
            octaves: 6,
            persistence: 0.5,
            scale: 100.0,
            seed: config.Seed);

        // Emit TerrainSourceSet event
        await _events.AppendAsync(
            worldId: worldId,
            tick: tick,
            eventType: "TerrainSourceSet",
            domainLayer: "Geology",
            entityType: "World",
            entityId: worldId,
            payload: JsonDocument.Parse($@"{{
                ""source"": ""ProceduralTectonics"",
                ""resolution"": 1024,
                ""checksum"": ""{_heightfield.ComputeChecksum(heightfield)}""
            }}"),
            ct: ct);

        return new PhysicalBootstrapResult
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics,
            HeightfieldResolution = 1024,
            HeightfieldChecksum = _heightfield.ComputeChecksum(heightfield)
        };
    }

    private async Task<PhysicalBootstrapResult> BootstrapKeyframedAsync(
        string worldId,
        WorldCreationConfig config,
        IReadOnlyList<Region> regions,
        long tick,
        CancellationToken ct)
    {
        // Register all keyframes
        foreach (var kf in config.Terrain.Keyframes!)
        {
            await _keyframes.RegisterKeyframeAsync(worldId, kf, ct);

            await _events.AppendAsync(
                worldId: worldId,
                tick: tick,
                eventType: "TerrainKeyframeRegistered",
                domainLayer: "Geology",
                entityType: "TerrainKeyframe",
                entityId: kf.Id,
                payload: JsonSerializer.SerializeToDocument(kf),
                ct: ct);
        }

        // Initialize heightfield from first keyframe
        var firstKf = config.Terrain.Keyframes.OrderBy(k => k.Tick.Value).First();
        var heightfield = await _keyframes.LoadKeyframeHeightfieldAsync(firstKf.Id, ct);

        return new PhysicalBootstrapResult
        {
            TerrainSource = TerrainSourceKind.ExternalKeyframed,
            KeyframeCount = config.Terrain.Keyframes.Count,
            HeightfieldChecksum = firstKf.HeightfieldChecksum
        };
    }
}
```

---

## 8. Stage 5: Primordial Bootstrap

### 8.1 Primordial Vocabulary Generation

```csharp
/// <summary>
/// Generates the primordial vocabulary (true names).
/// </summary>
public class PrimordialBootstrapper
{
    private readonly IPrimordialNameGenerator _generator;
    private readonly IPrimordialLexemeRepository _lexemes;
    private readonly IEventStore _events;

    public async Task<PrimordialBootstrapResult> BootstrapAsync(
        string worldId,
        WorldCreationConfig config,
        CancellationToken ct)
    {
        var tick = 0; // Primordial exists at genesis
        var rng = new Random((int)config.Seed + 2000);

        // Generate core semantic vocabulary
        var lexemes = new List<PrimordialLexeme>();

        // Mandatory semantic fields with minimum coverage
        var fieldCounts = new Dictionary<SemanticField, int>
        {
            [SemanticField.WATER] = 20,
            [SemanticField.EARTH] = 20,
            [SemanticField.FIRE] = 15,
            [SemanticField.AIR] = 15,
            [SemanticField.LIFE] = 20,
            [SemanticField.DEATH] = 10,
            [SemanticField.PERSON] = 25,
            [SemanticField.ANIMAL] = 30,
            [SemanticField.PLANT] = 25,
            [SemanticField.BODY] = 20,
            [SemanticField.FOOD] = 20,
            [SemanticField.TOOL] = 20,
            [SemanticField.BUILDING] = 15,
            [SemanticField.ABSTRACT] = 30,
            [SemanticField.EMOTION] = 25,
            [SemanticField.ACTION] = 40,
            [SemanticField.QUANTITY] = 20,
            [SemanticField.QUALITY] = 30,
            [SemanticField.TIME] = 20,
            [SemanticField.SPACE] = 25,
            [SemanticField.SOCIETY] = 20,
            [SemanticField.RELIGION] = 15,
            [SemanticField.MAGIC] = 20
        };

        foreach (var (field, count) in fieldCounts)
        {
            for (int i = 0; i < Math.Min(count, config.PrimordialLexemeCount / fieldCounts.Count); i++)
            {
                var lexeme = _generator.GenerateLexeme(field, rng);
                lexemes.Add(lexeme);
            }
        }

        // Fill remaining with random fields
        while (lexemes.Count < config.PrimordialLexemeCount)
        {
            var field = (SemanticField)rng.Next(Enum.GetValues<SemanticField>().Length);
            var lexeme = _generator.GenerateLexeme(field, rng);
            lexemes.Add(lexeme);
        }

        // Persist lexemes
        await _lexemes.BulkInsertAsync(worldId, lexemes, ct);

        // Emit vocabulary created event
        await _events.AppendAsync(
            worldId: worldId,
            tick: tick,
            eventType: "PrimordialVocabularyCreated",
            domainLayer: "Language",
            entityType: "PrimordialLexeme",
            entityId: $"primordial_{worldId}",
            payload: JsonDocument.Parse($@"{{
                ""totalLexemes"": {lexemes.Count},
                ""semanticFieldCoverage"": {JsonSerializer.Serialize(fieldCounts)},
                ""sampleLexemes"": {JsonSerializer.Serialize(lexemes.Take(10).Select(l => new {{ l.Id, l.TrueForm, l.Meaning }}))}
            }}"),
            ct: ct);

        return new PrimordialBootstrapResult
        {
            LexemeCount = lexemes.Count,
            SemanticFieldCoverage = fieldCounts
        };
    }
}
```

---

## 9. Stage 6 & 7: Species and Culture Seeds

### 9.1 Deferred Bootstrap

Species and culture seeding typically happens AFTER geological/biological simulation phases:

```csharp
/// <summary>
/// Seeds initial species (called after geological phase completes).
/// </summary>
public class SpeciesSeeder
{
    public async Task<SpeciesSeedResult> SeedInitialSpeciesAsync(
        string worldId,
        int speciesCount,
        CancellationToken ct)
    {
        // TODO: Implementation depends on RFC-007 (Species Evolution)
        // - Create primordial lifeforms
        // - Distribute across habitable regions
        // - Emit Speciation events

        throw new NotImplementedException("Implement after RFC-007");
    }
}

/// <summary>
/// Seeds initial cultures (called after biological phase completes).
/// </summary>
public class CultureSeeder
{
    public async Task<CultureSeedResult> SeedInitialCulturesAsync(
        string worldId,
        int cultureCount,
        CancellationToken ct)
    {
        // TODO: Implementation depends on RFC-006 (Culture & Politics)
        // - Create proto-cultures
        // - Found initial settlements
        // - Derive initial languages from Primordial
        // - Emit CultureFounded, SettlementFounded, LanguageSplit events

        throw new NotImplementedException("Implement after RFC-006");
    }
}
```

---

## 10. Stage 8: Validation

### 10.1 World Validation

```csharp
/// <summary>
/// Validates world is ready for simulation.
/// </summary>
public class WorldValidator
{
    private readonly IEventStore _events;
    private readonly IRegionRepository _regions;
    private readonly IHeightfieldService _heightfield;
    private readonly IPrimordialLexemeRepository _lexemes;

    public async Task<WorldValidationResult> ValidateAsync(
        string worldId,
        CancellationToken ct)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        // 1. Verify hash chain integrity
        var chainValid = await _events.VerifyHashChainAsync(worldId, ct);
        if (!chainValid)
            errors.Add("Hash chain integrity check failed");

        // 2. Verify Genesis event exists
        var genesis = await _events.GetFirstEventAsync(worldId, ct);
        if (genesis?.EventType != "Genesis")
            errors.Add("Genesis event missing or invalid");

        // 3. Verify regions exist and are connected
        var regions = await _regions.GetAllAsync(worldId, ct);
        if (regions.Count == 0)
            errors.Add("No regions found");

        var connectivity = ValidateRegionConnectivity(regions);
        if (!connectivity.IsConnected)
            errors.Add($"Region graph has {connectivity.ComponentCount} disconnected components");

        // 4. Verify region polygons
        foreach (var region in regions)
        {
            var validation = RegionValidation.Validate(region.Vertices);
            if (!validation.IsValid)
            {
                errors.AddRange(validation.Errors.Select(e => $"Region {region.Id}: {e}"));
            }
        }

        // 5. Verify heightfield initialized
        var hasHeightfield = await _heightfield.ExistsAsync(worldId, ct);
        if (!hasHeightfield)
            errors.Add("Heightfield not initialized");

        // 6. Verify primordial vocabulary
        var lexemeCount = await _lexemes.CountAsync(worldId, ct);
        if (lexemeCount < 100)
            warnings.Add($"Primordial vocabulary is small ({lexemeCount} lexemes)");

        if (lexemeCount == 0)
            errors.Add("Primordial vocabulary is empty");

        // Emit WorldReady event if valid
        if (errors.Count == 0)
        {
            await _events.AppendAsync(
                worldId: worldId,
                tick: await _events.GetLatestTickAsync(worldId, ct) + 1,
                eventType: "WorldReady",
                domainLayer: "World",
                entityType: "World",
                entityId: worldId,
                payload: JsonDocument.Parse($@"{{
                    ""regionCount"": {regions.Count},
                    ""lexemeCount"": {lexemeCount},
                    ""validationPassed"": true
                }}"),
                ct: ct);
        }

        return new WorldValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors,
            Warnings = warnings
        };
    }
}
```

---

## 11. API Example

### 11.1 Creating a World

```csharp
// Create Earth-like world
var config = WorldPresets.EarthLike("Middle Earth", seed: 42);
var result = await pipeline.CreateWorldAsync(config);

if (result.Success)
{
    Console.WriteLine($"Created world {result.WorldId}");
    Console.WriteLine($"  Events: {result.TotalEventCount}");
    Console.WriteLine($"  Duration: {result.Duration}");
}
else
{
    Console.WriteLine("World creation failed:");
    foreach (var error in result.Errors)
        Console.WriteLine($"  - {error}");
}
```

### 11.2 Creating a Paleo-Earth World

```csharp
// Define keyframes
var keyframes = new List<TerrainKeyframe>
{
    new TerrainKeyframe
    {
        Id = "kf_200Ma",
        WorldId = "", // Set by pipeline
        Tick = new CanonicalTick(0),
        AgeInMillionsOfYears = 200,
        SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
        ExternalSourceId = "PaleoDEM-200Ma",
        ExternalSourceVersion = "1.0",
        HeightfieldChecksum = "...",
        Anchoring = new TerrainAnchoringConfig
        {
            AnchorStrength = 0.7f,
            MaxDriftClu = 2.0f,
            LockBathymetry = true
        }
    },
    // ... more keyframes
};

var config = WorldPresets.PaleoEarth("Pangaea", seed: 42, keyframes);
var result = await pipeline.CreateWorldAsync(config);
```

---

## 12. Summary

This RFC establishes the **end-to-end world creation pipeline**:

1. **Configuration** via `WorldCreationConfig` with presets
2. **Genesis** event establishes hash chain root
3. **Spatial** bootstrap creates region graph
4. **Physical** bootstrap initializes terrain
5. **Primordial** bootstrap generates true names
6. **Validation** ensures simulation readiness

All stages emit events for full traceability.

---

## Related RFCs

| RFC     | Relationship                            |
| ------- | --------------------------------------- |
| RFC-001 | Architecture foundation                 |
| RFC-002 | Event sourcing (Genesis event)          |
| RFC-004 | Canonical units and primordial language |
| RFC-005 | Geology (terrain initialization)        |
| RFC-008 | Regions (spatial bootstrap)             |
| RFC-012 | ECS (simulation initialization)         |
| RFC-015 | Terrain keyframes                       |
| RFC-018 | Earth-scale constants                   |
| RFC-019 | Polygon validation                      |
