# RFC-014: Avalonia Desktop Host & Dev Inspector

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-02

## Depends On: RFC-001, RFC-002, RFC-004, RFC-009, RFC-012, Build-World RFC-021

---

## 1. Overview

This RFC defines **SimWorld.Host.Avalonia**, a desktop application for exploring and debugging Sim-World data. The primary goal is to build a **Dev World Inspector** early in development to validate architecture and data shapes, not to create a final "player UI."

Key concepts:

1. **Early Development Tool** - Start building immediately to catch design issues
2. **Read-Only Observer** - Consumes `IWorldStateReader`, doesn't modify simulation
3. **Time Travel UI** - Scrub timeline, jump to any tick, inspect causality chains
4. **Phased Development** - Start with stubs, evolve to real data

---

## 2. Motivation

### 2.1 Why Build Early?

Without visualization, problems are discovered late:

| Problem                       | When Discovered Without UI        | Cost                      |
| ----------------------------- | --------------------------------- | ------------------------- |
| Event payload too opaque      | When writing complex queries      | Refactor RFC-002 schemas  |
| Region identity confusion     | When debugging graph traversals   | Refactor RFC-008 RegionId |
| Causality chains unreadable   | When explaining behavior to users | Refactor RFC-010          |
| Tick→calendar mapping awkward | When users see nonsensical dates  | Refactor RFC-004          |

Building the UI early surfaces these issues **during design**, not after implementation.

### 2.2 Dev Inspector, Not Final UI

This is **not** a polished game UI. It's a development tool like:

- Godot's Inspector panel
- Unity's Hierarchy + Inspector
- Browser DevTools

Goals:

- **See real data** as soon as possible
- **Validate data shapes** match expectations
- **Debug causality** visually
- **Test time travel** before building APIs

### 2.3 Phased Approach

| Phase       | Goal          | Data Source                    |
| ----------- | ------------- | ------------------------------ |
| **Phase 0** | See something | Stub JSON files                |
| **Phase 1** | See real data | Event store + projectors       |
| **Phase 2** | Rich overlays | Full materialization (RFC-009) |
| **Phase 3** | Polish        | Production-ready UI            |

Start at Phase 0, evolve as backend matures.

---

## 3. Architecture

### 3.1 Component Diagram

```
┌─────────────────────────────────────────────────────────────────────────┐
│                      SimWorld.Host.Avalonia                              │
├─────────────────────────────────────────────────────────────────────────┤
│                                                                         │
│  ┌─────────────────┐    ┌─────────────────┐    ┌─────────────────────┐ │
│  │   MainWindow    │    │   ViewModels     │    │   Services          │ │
│  │   - Map Panel   │◄───│   - WorldVM      │◄───│   - WorldStateReader│ │
│  │   - Timeline    │    │   - RegionVM     │    │   - TimelineService │ │
│  │   - Inspector   │    │   - EventVM      │    │   - NavigationSvc   │ │
│  └─────────────────┘    └─────────────────┘    └─────────────────────┘ │
│          │                      │                        │              │
│          │                      │                        ▼              │
│          │                      │              ┌─────────────────────┐ │
│          │                      │              │ IWorldStateReader   │ │
│          │                      │              │ (interface)         │ │
│          │                      │              └─────────────────────┘ │
│          │                      │                        │              │
└──────────┼──────────────────────┼────────────────────────┼──────────────┘
           │                      │                        │
           │                      │                        ▼
           │                      │              ┌─────────────────────┐
           │                      │              │ Implementations:    │
           │                      │              │ - FakeWorldState    │
           │                      │              │ - ArangoWorldState  │
           │                      │              │ - ApiWorldState     │
           │                      │              └─────────────────────┘
           │                      │
           ▼                      ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                           Avalonia UI                                    │
│  - Canvas (map rendering)                                               │
│  - DataGrid (event list)                                                │
│  - TreeView (entity hierarchy)                                          │
│  - Slider (timeline scrubber)                                           │
└─────────────────────────────────────────────────────────────────────────┘
```

### 3.2 Key Dependencies

```xml
<PackageReference Include="Avalonia" Version="11.0.10" />
<PackageReference Include="Avalonia.Desktop" Version="11.0.10" />
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.2" />
<!-- Optional: Avalonia.Labs.Controls for advanced controls -->
```

### 3.3 Project Structure

```
SimWorld.Host.Avalonia/
├── App.axaml                   # Application entry
├── Program.cs                  # Entry point
├── ViewModels/
│   ├── MainWindowViewModel.cs
│   ├── WorldMapViewModel.cs
│   ├── TimelineViewModel.cs
│   ├── EntityInspectorViewModel.cs
│   └── EventListViewModel.cs
├── Views/
│   ├── MainWindow.axaml
│   ├── WorldMapView.axaml
│   ├── TimelineView.axaml
│   ├── EntityInspectorView.axaml
│   └── EventListView.axaml
├── Controls/
│   ├── RegionPolygonControl.cs # Custom control for regions
│   ├── EventMarkerControl.cs   # Timeline event markers
│   └── CausalityGraphControl.cs
├── Services/
│   ├── IWorldStateReader.cs    # Interface (from SimWorld.Core)
│   ├── FakeWorldStateReader.cs # Stub implementation
│   ├── NavigationService.cs
│   └── SelectionService.cs
└── Resources/
    ├── Styles.axaml
    ├── Icons/
    └── SampleData/
        └── fake_world.json     # Stub world for Phase 0
```

---

## 4. IWorldStateReader Interface

### 4.1 Core Interface

The UI depends **only** on this interface, never on ECS, database, or simulation internals.

**Contract Ownership:**

`IWorldStateReader` lives in a host-facing assembly (e.g., `SimWorld.Host.Abstractions`) and is allowed to evolve independently of internal projector/ECS APIs, as long as it remains backward-compatible for the desktop host. This separation ensures UI code doesn't break when internal implementations change.

```csharp
/// <summary>
/// Read-only view of world state for UI consumption.
/// This interface is the only contract between Host.Avalonia and the core.
/// </summary>
public interface IWorldStateReader
{
    /// <summary>Get high-level world info.</summary>
    Task<WorldSummary> GetWorldSummaryAsync(WorldId worldId, CancellationToken ct = default);

    /// <summary>Get all regions at a specific tick.</summary>
    Task<IReadOnlyList<RegionView>> GetRegionsAsync(WorldId worldId, long tick, CancellationToken ct = default);

    /// <summary>Get events in a tick range.</summary>
    Task<IReadOnlyList<WorldEventView>> GetEventsAsync(
        WorldId worldId,
        long fromTick,
        long toTick,
        EventFilter? filter = null,
        CancellationToken ct = default);

    /// <summary>Get details for a specific entity.</summary>
    Task<EntityDetails> GetEntityDetailsAsync(string entityId, long? atTick = null, CancellationToken ct = default);

    /// <summary>Get a causal chain starting from an event.</summary>
    Task<CausalChainView> GetCausalChainAsync(string eventId, CancellationToken ct = default);

    /// <summary>Get available snapshots for time travel.</summary>
    Task<IReadOnlyList<SnapshotInfo>> GetSnapshotsAsync(WorldId worldId, CancellationToken ct = default);

    /// <summary>Subscribe to live events (for running simulation).</summary>
    IAsyncEnumerable<WorldEventView> SubscribeToEventsAsync(WorldId worldId, CancellationToken ct = default);

    // ─────────────────────────────────────────────────────────
    // MULTI-WORLD ECS INTROSPECTION (RFC-012)
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Get the list of ECS domain worlds (Physical, Eco, Socio-Cultural).
    /// </summary>
    Task<IReadOnlyList<EcsDomainInfo>> GetEcsDomainsAsync(WorldId worldId, CancellationToken ct = default);

    /// <summary>
    /// Get current tick for a specific ECS domain (domains may have different tick rates).
    /// </summary>
    Task<EcsDomainTick> GetEcsDomainTickAsync(WorldId worldId, string domainName, CancellationToken ct = default);

    /// <summary>
    /// Get state slice for a specific ECS domain at a tick.
    /// </summary>
    Task<EcsDomainState> GetEcsDomainStateAsync(
        WorldId worldId,
        string domainName,
        long? tick = null,
        CancellationToken ct = default);

    /// <summary>
    /// Get synchronization status across all ECS domains.
    /// </summary>
    Task<MultiWorldSyncStatus> GetMultiWorldSyncStatusAsync(WorldId worldId, CancellationToken ct = default);

    // ─────────────────────────────────────────────────────────
    // SCALE & CONSTANTS (RFC-018)
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Get the canonical scale for coordinate/distance display.
    /// </summary>
    Task<CanonicalScale> GetWorldScaleAsync(WorldId worldId, CancellationToken ct = default);

    /// <summary>
    /// Get current simulation phase for tick interpretation.
    /// </summary>
    Task<SimulationPhase> GetCurrentPhaseAsync(WorldId worldId, CancellationToken ct = default);
}
```

### 4.2 View Models (DTOs)

```csharp
public record WorldSummary(
    WorldId Id,
    string Name,
    long CurrentTick,
    long EarliestTick,
    long LatestTick,
    int RegionCount,
    int SpeciesCount,
    int CultureCount,
    int LanguageCount,
    DateTimeOffset CreatedAt
);

public record RegionView(
    string RegionId,
    string Name,
    IReadOnlyList<PointF> Polygon,  // For rendering
    string BiomeType,
    float Elevation,
    float Temperature,
    float Moisture,
    string? OwnerStateId,
    string? DominantCultureId,
    IReadOnlyList<string> SpeciesIds
);

public record WorldEventView(
    string EventId,
    long Tick,
    string EventType,
    string DomainLayer,
    string EntityType,
    string EntityId,
    string? CausalEventId,
    string? CausalChainId,
    JsonDocument Payload,
    string Hash
);

public record EntityDetails(
    string EntityId,
    string EntityType,
    JsonDocument Properties,
    IReadOnlyList<RelatedEntity> Related,
    IReadOnlyList<WorldEventView> RecentEvents
);

public record CausalChainView(
    string ChainId,
    WorldEventView RootEvent,
    IReadOnlyList<CausalChainNode> Nodes
);

public record CausalChainNode(
    WorldEventView Event,
    IReadOnlyList<CausalChainNode> Children
);

public record EventFilter(
    IReadOnlyList<string>? DomainLayers = null,
    IReadOnlyList<string>? EventTypes = null,
    string? EntityId = null,
    string? CausalChainId = null
);

// ─────────────────────────────────────────────────────────
// MULTI-WORLD ECS VIEW MODELS (RFC-012)
// ─────────────────────────────────────────────────────────

/// <summary>
/// Information about an ECS domain world (Physical, Eco, Socio-Cultural).
/// </summary>
public record EcsDomainInfo(
    string Name,
    string Description,
    IReadOnlyList<string> ComponentTypes,
    long EntityCount,
    int ArchetypeCount
);

/// <summary>
/// Tick information for a specific ECS domain.
/// </summary>
public record EcsDomainTick(
    string DomainName,
    long CurrentTick,
    long TickRateYears,
    SimulationPhase Phase
);

/// <summary>
/// State slice for a specific ECS domain.
/// </summary>
public record EcsDomainState(
    string DomainName,
    long Tick,
    long EntityCount,
    IReadOnlyDictionary<string, int> ComponentCounts,
    IReadOnlyList<ArchetypeInfo> Archetypes,
    JsonDocument? SampleEntities
);

/// <summary>
/// Information about an ECS archetype.
/// </summary>
public record ArchetypeInfo(
    int ArchetypeId,
    IReadOnlyList<string> ComponentTypes,
    int EntityCount
);

/// <summary>
/// Synchronization status across multiple ECS domains.
/// </summary>
public record MultiWorldSyncStatus(
    bool IsSynchronized,
    IReadOnlyDictionary<string, long> DomainTicks,
    IReadOnlyList<string> PendingSyncDomains,
    long? LastSyncTick
);
```

### 4.3 Stub Implementation (Phase 0)

```csharp
/// <summary>
/// Fake implementation that loads from JSON files.
/// Used for UI development before real backend exists.
/// </summary>
public class FakeWorldStateReader : IWorldStateReader
{
    private readonly FakeWorldData _data;

    public FakeWorldStateReader(string jsonPath)
    {
        var json = File.ReadAllText(jsonPath);
        _data = JsonSerializer.Deserialize<FakeWorldData>(json)!;
    }

    public Task<WorldSummary> GetWorldSummaryAsync(WorldId worldId, CancellationToken ct = default)
    {
        return Task.FromResult(new WorldSummary(
            Id: worldId,
            Name: _data.Name,
            CurrentTick: _data.CurrentTick,
            EarliestTick: 0,
            LatestTick: _data.CurrentTick,
            RegionCount: _data.Regions.Count,
            SpeciesCount: _data.Species.Count,
            CultureCount: _data.Cultures.Count,
            LanguageCount: _data.Languages.Count,
            CreatedAt: DateTimeOffset.UtcNow
        ));
    }

    public Task<IReadOnlyList<RegionView>> GetRegionsAsync(WorldId worldId, long tick, CancellationToken ct = default)
    {
        // Return all regions (fake doesn't support tick-based queries yet)
        return Task.FromResult<IReadOnlyList<RegionView>>(_data.Regions);
    }

    // ... other methods return fake data
}
```

---

## 5. UI Components

### 5.1 Main Layout

```
┌─────────────────────────────────────────────────────────────────────────┐
│  [World: Example World]  [Tick: 42,000]  [▶ Run] [⏸ Pause] [⏹ Stop]    │
├─────────────────────────────────────────────────────────────────────────┤
│                                                    │                    │
│                                                    │   ENTITY           │
│                                                    │   INSPECTOR        │
│                   WORLD MAP                        │   ─────────────    │
│                   (region polygons)                │   Region: r_001    │
│                                                    │   Biome: Forest    │
│                                                    │   Elevation: 342m  │
│                                                    │   Owner: State A   │
│                                                    │                    │
│                                                    │   Related:         │
│                                                    │   - Culture X      │
│                                                    │   - Species Y, Z   │
├────────────────────────────────────────────────────┴────────────────────┤
│  TIMELINE                                                                │
│  [|----●-------●------------●------------------------------●-------|]   │
│   0   1000   5000        15000                           42000          │
│                                                                          │
│  EVENT LIST (filtered by selection)                                      │
│  ┌────────────────────────────────────────────────────────────────────┐ │
│  │ Tick   | Type              | Domain    | Entity     | Chain       │ │
│  │ 42000  │ ErosionEpoch      │ Geology   │ r_001      │ -           │ │
│  │ 41500  │ SpeciesDecline    │ Species   │ sp_wolf    │ chain_001   │ │
│  │ 41000  │ DroughtBegin      │ Climate   │ r_001      │ chain_001   │ │
│  └────────────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────────────┘
```

### 5.2 World Map View

```csharp
public partial class WorldMapViewModel : ViewModelBase
{
    private readonly IWorldStateReader _reader;
    private readonly ISelectionService _selection;

    [ObservableProperty]
    private ObservableCollection<RegionViewModel> _regions = new();

    [ObservableProperty]
    private long _currentTick;

    [ObservableProperty]
    private MapLayer _activeLayer = MapLayer.Biome;

    public enum MapLayer { Biome, Elevation, Climate, Political, Species, Language }

    [RelayCommand]
    private async Task LoadRegionsAsync()
    {
        var regions = await _reader.GetRegionsAsync(_worldId, CurrentTick);
        Regions.Clear();
        foreach (var r in regions)
        {
            Regions.Add(new RegionViewModel(r, _activeLayer));
        }
    }

    [RelayCommand]
    private void SelectRegion(string regionId)
    {
        _selection.SelectEntity(regionId);
    }
}
```

### 5.3 Timeline View

```csharp
public partial class TimelineViewModel : ViewModelBase
{
    private readonly IWorldStateReader _reader;

    [ObservableProperty]
    private long _currentTick;

    [ObservableProperty]
    private long _minTick;

    [ObservableProperty]
    private long _maxTick;

    [ObservableProperty]
    private ObservableCollection<EventMarkerViewModel> _eventMarkers = new();

    partial void OnCurrentTickChanged(long value)
    {
        // Notify other views to refresh at new tick
        Messenger.Send(new TickChangedMessage(value));
    }

    [RelayCommand]
    private async Task JumpToSnapshotAsync(SnapshotInfo snapshot)
    {
        CurrentTick = snapshot.Tick;
        await RefreshAsync();
    }

    [RelayCommand]
    private void JumpToEvent(WorldEventView evt)
    {
        CurrentTick = evt.Tick;
        _selection.SelectEntity(evt.EntityId);
    }
}
```

### 5.4 Entity Inspector View

```csharp
public partial class EntityInspectorViewModel : ViewModelBase
{
    private readonly IWorldStateReader _reader;

    [ObservableProperty]
    private EntityDetails? _selectedEntity;

    [ObservableProperty]
    private ObservableCollection<WorldEventView> _entityEvents = new();

    [ObservableProperty]
    private ObservableCollection<RelatedEntityViewModel> _relatedEntities = new();

    public async Task LoadEntityAsync(string entityId)
    {
        var details = await _reader.GetEntityDetailsAsync(entityId, _currentTick);
        SelectedEntity = details;

        EntityEvents.Clear();
        foreach (var evt in details.RecentEvents)
            EntityEvents.Add(evt);

        RelatedEntities.Clear();
        foreach (var rel in details.Related)
            RelatedEntities.Add(new RelatedEntityViewModel(rel));
    }

    [RelayCommand]
    private async Task ShowCausalChainAsync(WorldEventView evt)
    {
        var chain = await _reader.GetCausalChainAsync(evt.EventId);
        // Show in popup or side panel
        await ShowCausalityDialogAsync(chain);
    }
}
```

### 5.5 Causality Visualization

When clicking an event, show its causal chain:

```
┌─────────────────────────────────────────────────────────────────────────┐
│  CAUSAL CHAIN: chain_001                                                 │
├─────────────────────────────────────────────────────────────────────────┤
│                                                                          │
│    ┌────────────────┐                                                   │
│    │ DroughtBegin   │  (Root Cause)                                     │
│    │ Tick: 40000    │                                                   │
│    │ Climate Layer  │                                                   │
│    └───────┬────────┘                                                   │
│            │                                                            │
│            ▼                                                            │
│    ┌────────────────┐                                                   │
│    │ FamineEvent    │                                                   │
│    │ Tick: 40500    │                                                   │
│    │ Derived        │                                                   │
│    └───────┬────────┘                                                   │
│            │                                                            │
│      ┌─────┴─────┐                                                      │
│      ▼           ▼                                                      │
│  ┌──────────┐ ┌──────────────┐                                         │
│  │ Species  │ │ Culture      │                                         │
│  │ Decline  │ │ Migration    │                                         │
│  │ (wolf)   │ │ (tribe_001)  │                                         │
│  │ Tick:    │ │ Tick: 41000  │                                         │
│  │ 41500    │ └──────┬───────┘                                         │
│  └──────────┘        │                                                  │
│                      ▼                                                  │
│              ┌──────────────┐                                           │
│              │ Border       │                                           │
│              │ Conflict     │                                           │
│              │ Tick: 41200  │  ◄── Currently selected                   │
│              └──────────────┘                                           │
│                                                                          │
└─────────────────────────────────────────────────────────────────────────┘
```

---

## 6. Map Rendering

### 6.1 Region Polygons

Basic region rendering using Avalonia's drawing API:

```csharp
public class WorldMapControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<RegionView>?> RegionsProperty =
        AvaloniaProperty.Register<WorldMapControl, IReadOnlyList<RegionView>?>(nameof(Regions));

    public IReadOnlyList<RegionView>? Regions
    {
        get => GetValue(RegionsProperty);
        set => SetValue(RegionsProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (Regions == null) return;

        foreach (var region in Regions)
        {
            var brush = GetBrushForRegion(region);
            var geometry = CreatePolygonGeometry(region.Polygon);
            context.DrawGeometry(brush, _strokePen, geometry);
        }
    }

    private IBrush GetBrushForRegion(RegionView region) => _activeLayer switch
    {
        MapLayer.Biome => BiomeColors.GetBrush(region.BiomeType),
        MapLayer.Elevation => ElevationColors.GetBrush(region.Elevation),
        MapLayer.Climate => ClimateColors.GetBrush(region.Temperature, region.Moisture),
        MapLayer.Political => PoliticalColors.GetBrush(region.OwnerStateId),
        _ => Brushes.Gray
    };
}
```

### 6.2 Layer Toggle

```axaml
<StackPanel Orientation="Horizontal" Spacing="4">
    <RadioButton GroupName="Layer" Content="Biome" IsChecked="{Binding ActiveLayer, Converter={StaticResource EnumConverter}, ConverterParameter=Biome}" />
    <RadioButton GroupName="Layer" Content="Elevation" IsChecked="{Binding ActiveLayer, Converter={StaticResource EnumConverter}, ConverterParameter=Elevation}" />
    <RadioButton GroupName="Layer" Content="Climate" IsChecked="{Binding ActiveLayer, Converter={StaticResource EnumConverter}, ConverterParameter=Climate}" />
    <RadioButton GroupName="Layer" Content="Political" IsChecked="{Binding ActiveLayer, Converter={StaticResource EnumConverter}, ConverterParameter=Political}" />
    <RadioButton GroupName="Layer" Content="Species" IsChecked="{Binding ActiveLayer, Converter={StaticResource EnumConverter}, ConverterParameter=Species}" />
    <RadioButton GroupName="Layer" Content="Language" IsChecked="{Binding ActiveLayer, Converter={StaticResource EnumConverter}, ConverterParameter=Language}" />
</StackPanel>
```

### 6.3 Future: WebGPU Integration

For Phase 2+, the map can share GPU context with simulation (RFC-013):

```csharp
public class GpuMapRenderer : IMapRenderer
{
    private readonly IGpuContext _gpu; // Shared with simulation

    public void RenderHeightfield(DrawingContext context, int heightfieldBufferId)
    {
        // Render heightfield texture directly from GPU buffer
        var texture = _gpu.GetTexture(heightfieldBufferId);
        context.DrawImage(texture, bounds);
    }
}
```

---

## 7. Tile Rendering & MBTiles Cache

For smooth pan/zoom at large scales, sim-world uses **BruTile + MBTiles** tile caching (adapted from build-world RFC-021). This separates rendering concerns from the core simulation.

### 7.1 Architecture Overview

```
┌──────────────────────────────────────────────────────────────────────────┐
│  SIM-WORLD TILE RENDERING PIPELINE                                       │
├──────────────────────────────────────────────────────────────────────────┤
│                                                                          │
│  ┌─────────────────┐      ┌─────────────────┐      ┌─────────────────┐  │
│  │   ArangoDB      │─────▶│  Tile Renderer  │─────▶│   MBTiles       │  │
│  │   Projections   │      │  (per layer)    │      │   Cache         │  │
│  │   + Events      │      │  PNG / WebP     │      │   (SQLite)      │  │
│  └─────────────────┘      └─────────────────┘      └────────┬────────┘  │
│                                                              │           │
│                                                              ▼           │
│                                                    ┌─────────────────┐  │
│                                                    │   Mapsui /      │  │
│                                                    │   Avalonia      │  │
│                                                    │   Map Control   │  │
│                                                    └─────────────────┘  │
│                                                                          │
└──────────────────────────────────────────────────────────────────────────┘
```

**Key Insight**: Rendered tiles are a **visualization cache**, not the authoritative data. If world state changes, tiles are invalidated and re-rendered on demand.

### 7.2 IWorldTileCache Interface

```csharp
/// <summary>
/// Provides tile caching for map visualization.
/// Implementations use MBTiles (SQLite) for persistence.
/// </summary>
public interface IWorldTileCache
{
    /// <summary>
    /// Get a tile from cache, or render and cache if missing.
    /// </summary>
    /// <param name="tileIndex">BruTile tile index (level, row, col)</param>
    /// <param name="layer">Map layer (biome, elevation, political, etc.)</param>
    /// <param name="tick">World tick for temporal maps (null = current)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>PNG/WebP tile bytes, or null if rendering failed</returns>
    Task<byte[]?> GetTileAsync(
        TileIndex tileIndex,
        MapLayer layer,
        long? tick = null,
        CancellationToken ct = default);

    /// <summary>
    /// Invalidate all tiles for a layer (e.g., after event replay).
    /// </summary>
    void InvalidateLayer(MapLayer layer);

    /// <summary>
    /// Invalidate all tiles (e.g., after switching worlds).
    /// </summary>
    void InvalidateAll();

    /// <summary>
    /// Get the tile schema for coordinate conversion.
    /// </summary>
    ITileSchema TileSchema { get; }
}

/// <summary>
/// Map layers supported by tile rendering.
/// </summary>
public enum MapLayer
{
    Biome,
    Elevation,
    Temperature,
    Precipitation,
    Political,
    Cultural,
    Language,
    Species,
    Composite  // All layers combined
}
```

### 7.3 WorldTileSchema

Maps canonical coordinates (RFC-004 §2.7) to BruTile tile indices:

```csharp
/// <summary>
/// Custom BruTile schema for sim-world canonical coordinates.
/// </summary>
public class WorldTileSchema : ITileSchema
{
    private readonly CanonicalExtent _worldExtent;
    private readonly Dictionary<int, Resolution> _resolutions;

    public WorldTileSchema(CanonicalScale scale, int maxZoom = 10, int tileSize = 256)
    {
        _worldExtent = scale.WorldExtent;
        Format = "png";
        Name = "SimWorld";
        Srs = "SIMWORLD:1";  // Custom "projection" for fantasy world

        // BruTile extent from canonical extent
        Extent = new Extent(
            _worldExtent.MinX,
            _worldExtent.MinY,
            _worldExtent.MaxX,
            _worldExtent.MaxY);

        // Generate zoom level resolutions (quadtree subdivision)
        _resolutions = new Dictionary<int, Resolution>();
        var unitsPerPixel = _worldExtent.Width / tileSize;
        for (int level = 0; level <= maxZoom; level++)
        {
            _resolutions[level] = new Resolution(level, unitsPerPixel);
            unitsPerPixel /= 2.0;
        }
    }

    public Extent Extent { get; }
    public string Name { get; }
    public string Format { get; }
    public string Srs { get; }

    public IReadOnlyDictionary<int, Resolution> Resolutions => _resolutions;

    public int GetTileWidth(int level) => 256;
    public int GetTileHeight(int level) => 256;
}
```

### 7.4 MBTiles Storage

MBTiles (SQLite) stores rendered tiles:

```csharp
/// <summary>
/// MBTiles-backed tile cache implementation.
/// One .mbtiles file per world per layer (or combined).
/// </summary>
public class MBTilesTileCache : IWorldTileCache, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ITileRenderer _renderer;
    private readonly ITileSchema _schema;

    public MBTilesTileCache(
        string mbtFilePath,
        ITileRenderer renderer,
        ITileSchema schema)
    {
        _connection = new SqliteConnection($"Data Source={mbtFilePath}");
        _connection.Open();
        _renderer = renderer;
        _schema = schema;

        InitializeTables();
    }

    private void InitializeTables()
    {
        // Standard MBTiles schema
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS tiles (
                zoom_level INTEGER NOT NULL,
                tile_column INTEGER NOT NULL,
                tile_row INTEGER NOT NULL,
                tile_data BLOB NOT NULL,
                layer TEXT NOT NULL,
                tick INTEGER,
                PRIMARY KEY (zoom_level, tile_column, tile_row, layer, tick)
            );
            CREATE TABLE IF NOT EXISTS metadata (
                name TEXT PRIMARY KEY,
                value TEXT
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public async Task<byte[]?> GetTileAsync(
        TileIndex index,
        MapLayer layer,
        long? tick,
        CancellationToken ct)
    {
        // Try cache first
        var cached = await GetCachedTileAsync(index, layer, tick, ct);
        if (cached != null) return cached;

        // Render and cache
        var rendered = await _renderer.RenderTileAsync(index, layer, tick, ct);
        if (rendered != null)
            await StoreTileAsync(index, layer, tick, rendered, ct);

        return rendered;
    }

    // ... cache lookup/storage methods ...
}
```

### 7.5 Layer-Specific Rendering

Each map layer has its own tile renderer:

```csharp
public interface ITileRenderer
{
    Task<byte[]?> RenderTileAsync(
        TileIndex index,
        MapLayer layer,
        long? tick,
        CancellationToken ct);
}

public class WorldTileRenderer : ITileRenderer
{
    private readonly IWorldStateReader _stateReader;
    private readonly IRegionRenderer _regionRenderer;

    public async Task<byte[]?> RenderTileAsync(
        TileIndex index,
        MapLayer layer,
        long? tick,
        CancellationToken ct)
    {
        // Get regions that intersect this tile
        var tileBounds = _schema.GetExtentOfTile(index);
        var regions = await _stateReader.GetRegionsInBoundsAsync(
            tileBounds.MinX, tileBounds.MinY,
            tileBounds.MaxX, tileBounds.MaxY,
            tick, ct);

        // Render to PNG
        using var bitmap = new SKBitmap(256, 256);
        using var canvas = new SKCanvas(bitmap);

        _regionRenderer.Render(canvas, regions, layer, tileBounds);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 80);
        return data.ToArray();
    }
}
```

### 7.6 Mapsui Integration

For smooth pan/zoom, use Mapsui with the tile source:

```csharp
public class WorldMapView : UserControl
{
    private readonly MapControl _mapControl;

    public WorldMapView(IWorldTileCache tileCache)
    {
        _mapControl = new MapControl();

        // Create BruTile tile source backed by our cache
        var tileSource = new SimWorldTileSource(tileCache, MapLayer.Composite);

        // Add as Mapsui layer
        var tileLayer = new TileLayer(tileSource)
        {
            Name = "World"
        };

        _mapControl.Map.Layers.Add(tileLayer);
        Content = _mapControl;
    }
}

/// <summary>
/// BruTile ITileSource implementation backed by IWorldTileCache.
/// </summary>
public class SimWorldTileSource : ITileSource
{
    private readonly IWorldTileCache _cache;
    private readonly MapLayer _layer;

    public SimWorldTileSource(IWorldTileCache cache, MapLayer layer)
    {
        _cache = cache;
        _layer = layer;
        Schema = cache.TileSchema;
    }

    public ITileSchema Schema { get; }
    public string Name => $"SimWorld-{_layer}";

    public byte[]? GetTile(TileInfo tileInfo)
    {
        // Synchronous wrapper for BruTile interface
        return _cache.GetTileAsync(
            tileInfo.Index,
            _layer,
            tick: null,
            CancellationToken.None
        ).GetAwaiter().GetResult();
    }
}
```

### 7.7 Cache Invalidation

Tiles are invalidated when world state changes:

```csharp
// In TimelineViewModel or after event replay:
public async Task OnTickChanged(long newTick)
{
    // If jumping backward, invalidate tiles that may have changed
    if (newTick < _lastRenderedTick)
    {
        _tileCache.InvalidateAll();
    }
    else
    {
        // Forward movement: only invalidate layers affected by recent events
        var recentEvents = await _reader.GetEventsInRangeAsync(_lastRenderedTick, newTick);
        foreach (var layer in GetAffectedLayers(recentEvents))
        {
            _tileCache.InvalidateLayer(layer);
        }
    }

    _lastRenderedTick = newTick;
}

private IEnumerable<MapLayer> GetAffectedLayers(IEnumerable<WorldEventView> events)
{
    foreach (var evt in events)
    {
        yield return evt.DomainLayer switch
        {
            "Geology" => MapLayer.Elevation,
            "Climate" => MapLayer.Temperature,
            "Species" => MapLayer.Species,
            "Culture" => MapLayer.Cultural,
            "Political" => MapLayer.Political,
            "Language" => MapLayer.Language,
            _ => MapLayer.Composite
        };
    }
}
```

### 7.8 File Layout

```
{world_data_dir}/
├── tiles/
│   ├── biome.mbtiles
│   ├── elevation.mbtiles
│   ├── political.mbtiles
│   ├── cultural.mbtiles
│   └── composite.mbtiles   ← Combined layers for fast viewing
└── ...
```

> **Note**: MBTiles files are **derived artifacts**, not source data. They can be regenerated from ArangoDB projections at any time.

### 7.9 Future: HTTP Tile Server

For external GIS tool interop (QGIS, Leaflet), expose tiles via HTTP:

```csharp
// Minimal ASP.NET Core endpoint (future work)
app.MapGet("/tiles/{layer}/{z}/{x}/{y}.png", async (
    string layer,
    int z, int x, int y,
    IWorldTileCache cache) =>
{
    var mapLayer = Enum.Parse<MapLayer>(layer, ignoreCase: true);
    var tileIndex = new TileIndex(x, y, z);
    var tile = await cache.GetTileAsync(tileIndex, mapLayer);

    return tile != null
        ? Results.Bytes(tile, "image/png")
        : Results.NotFound();
});
```

---

## 8. Debug Features

### 8.1 Multi-World ECS Representation

RFC-012 introduces multiple ECS worlds (Physical, Eco, Socio-Cultural). The debug panel reflects this:

```
┌───────────────────────────────────────────────────────────────────┐
│  DEBUG PANEL                                                       │
├───────────────────────────────────────────────────────────────────┤
│  [Physical ●] [Eco] [Socio-Cultural]   ← Tabs per ECS world        │
├───────────────────────────────────────────────────────────────────┤
│  Physical World                                                    │
│  ─────────────                                                      │
│  Entities: 15,234                                                  │
│  Archetypes: 12                                                    │
│                                                                    │
│  Components:                                                       │
│  - HeightFieldRef: 1 entity                                        │
│  - RegionRef: 15,000 entities                                      │
│  - ClimateCell: 15,000 entities                                    │
│  - GpuBufferRef: 5 entities                                        │
└───────────────────────────────────────────────────────────────────┘
```

**UI Rules:**

- Main map view is **world-level** (unified across all domains)
- Debug panel has **tabs per ECS world** (Physical, Eco, Socio-Cultural)
- Entity inspector shows **origin world** when inspecting ECS components
- Events are color-coded by domain layer for quick identification

### 7.2 Raw ECS Inspection

For debugging, show raw ECS components:

```csharp
public interface IWorldStateReader
{
    // ... other methods ...

    /// <summary>
    /// Get raw ECS snapshot for debugging.
    /// Only available when host is connected to live simulation.
    /// </summary>
    Task<EcsDebugSnapshot?> GetEcsDebugSnapshotAsync(string domainName, CancellationToken ct = default);
}

public record EcsDebugSnapshot(
    string DomainName,
    long EntityCount,
    IReadOnlyList<ArchetypeInfo> Archetypes,
    IReadOnlyList<ComponentDump> SampleComponents
);
```

### 7.2 Event Payload Viewer

Show raw JSON payload for any event:

```axaml
<TreeView ItemsSource="{Binding SelectedEvent.Payload}">
    <TreeView.ItemTemplate>
        <TreeDataTemplate ItemsSource="{Binding Children}">
            <StackPanel Orientation="Horizontal">
                <TextBlock Text="{Binding Key}" FontWeight="Bold" />
                <TextBlock Text=": " />
                <TextBlock Text="{Binding Value}" />
            </StackPanel>
        </TreeDataTemplate>
    </TreeView.ItemTemplate>
</TreeView>
```

### 7.3 GPU Buffer Viewer

Visualize GPU buffers (RFC-013) as heatmaps:

```csharp
public class GpuBufferDebugPanel : UserControl
{
    [ObservableProperty]
    private IReadOnlyList<BufferInfo> _availableBuffers;

    [ObservableProperty]
    private BufferInfo? _selectedBuffer;

    [ObservableProperty]
    private IBitmap? _bufferVisualization;

    [RelayCommand]
    private async Task VisualizeBufferAsync(BufferInfo buffer)
    {
        var data = await _gpu.DownloadBufferAsync(buffer.Id);
        BufferVisualization = RenderAsHeatmap(data, buffer.Width, buffer.Height);
    }
}
```

---

## 9. Platform Notes

### 9.1 Primary Target: Windows

- Windows 10/11
- .NET 8+
- Avalonia 11.x

### 9.2 Cross-Platform Design

Design decisions for future portability:

- No Windows-specific APIs in core logic
- Use Avalonia's cross-platform abstractions
- File paths handled via `Path.Combine()`
- Settings stored in user profile directory

### 8.3 Future: macOS/Linux

```xml
<!-- Multi-target in csproj -->
<RuntimeIdentifiers>win-x64;linux-x64;osx-x64</RuntimeIdentifiers>
```

---

## 10. Integration with Other RFCs

### 9.1 With RFC-002 (Events)

- Event timeline shows `WorldEventView` records
- Causality chains use `CausalEventId`/`CausalChainId`
- Hash shown in debug mode for verification

### 9.2 With RFC-004 (Calendars)

Timeline can display human-readable dates:

```csharp
public string FormatTick(long tick)
{
    var calendar = _worldInfo.CalendarSystem;
    return calendar.TickToDate(tick).ToString(); // "Year 342, Month 3, Day 15"
}
```

### 9.3 With RFC-009 (Materialization)

Real `IWorldStateReader` implementation backed by projectors:

```csharp
public class ProjectorWorldStateReader : IWorldStateReader
{
    private readonly IProjectorRegistry _projectors;
    private readonly IEventStore _events;

    public async Task<IReadOnlyList<RegionView>> GetRegionsAsync(WorldId worldId, long tick, CancellationToken ct)
    {
        var snapshot = await _projectors.GetSnapshotAtTickAsync<RegionProjection>(worldId, tick, ct);
        return snapshot.Regions.Select(r => r.ToView()).ToList();
    }
}
```

### 9.4 With RFC-012 (Multi-World ECS)

Debug mode can show per-world ECS state:

```csharp
// Tab per world
[Physical World] [Eco World] [Socio-Cultural World]

// Show entities and components for selected world
```

### 9.5 With RFC-013 (WebGPU)

Share GPU context for efficient buffer visualization:

```csharp
var gpu = new WebGpuContext(headless: false, surface: avaloniaWindow);

// Simulation uses same context
var simulation = new SimulationOrchestrator(gpu);

// UI can visualize GPU buffers directly
var mapRenderer = new GpuMapRenderer(gpu);
```

---

## 11. Development Phases

### 10.1 Phase 0: Stub Data (Start Now)

**Goal**: See something on screen with fake data.

Deliverables:

- [x] Project structure
- [x] `IWorldStateReader` interface
- [x] `FakeWorldStateReader` with JSON file
- [x] Basic map view (rectangles/hexes, not real polygons)
- [x] Basic timeline (scrubber, no markers yet)
- [x] Basic inspector (shows JSON properties)

Duration: 1-2 days

### 10.2 Phase 1: Real Data Connection

**Goal**: Connect to actual event store and projectors.

Deliverables:

- [ ] `ArangoWorldStateReader` implementation
- [ ] Real region polygons from RFC-008
- [ ] Event markers on timeline
- [ ] Entity linking (click region → show cultures)

Duration: 1 week

### 10.3 Phase 2: Rich Features

**Goal**: Full causality visualization, all overlays.

Deliverables:

- [ ] Causality chain visualization
- [ ] All map layers (biome, climate, political, species, language)
- [ ] Multi-script text rendering (RFC-003)
- [ ] Live event subscription
- [ ] GPU buffer debugging (RFC-013)

Duration: 2-3 weeks

### 10.4 Phase 3: Polish

**Goal**: Production-ready UI.

Deliverables:

- [ ] Keyboard shortcuts
- [ ] Preferences/settings
- [ ] Dark/light themes
- [ ] Performance optimization
- [ ] Help/documentation

Duration: Ongoing

### 10.5 Time Travel Performance

Jumping to distant ticks (e.g., tick 10M) may require expensive operations:

- Rebuilding world state from snapshot + event tail
- Heavy Arango queries for materialization
- GPU buffer reconstruction

**UI Resilience:**

- `IWorldStateReader` implementations should paginate or stream large results
- Show spinner overlay in map/timeline during deep time-travel jumps
- Cache recently visited ticks for quick back-navigation
- Display "Rebuilding world state..." message with progress indicator

```csharp
// Timeline shows loading state during expensive jumps
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(IsLoadingOverlayVisible))]
private bool _isLoadingWorldState;

public bool IsLoadingOverlayVisible => _isLoadingWorldState;
```

### 10.6 Planned Interactions

Future power-user features for causality exploration:

| Interaction                                     | Action                                                         |
| ----------------------------------------------- | -------------------------------------------------------------- |
| Right-click event → "Jump to causal root"       | Navigate to the root event that started the causal chain       |
| Right-click event → "Show all effects"          | Highlight all downstream events in this chain                  |
| Right-click region → "Events in last N ticks"   | Filter event list to show only events affecting this region    |
| Right-click entity → "Show ancestry"            | Display evolution/derivation tree (species, language, culture) |
| Ctrl+Click event → "Compare at different ticks" | Open side-by-side view of entity state at two points in time   |

These interactions leverage the causality graph (RFC-010) and ancestry edges (RFC-001) to provide deep exploration capabilities.

---

## 12. Open Questions

1. **Embedded vs Remote**: Should host embed sim-core or connect via API?
2. **Live Simulation Control**: Can UI start/stop/step simulation, or read-only?
3. **Multi-Window**: Support multiple map views at different ticks?
4. **Export**: Export screenshots, event logs, region data?
5. **MCP Integration**: Allow AI agents to request views via MCP protocol?

---

## 13. Related RFCs

| RFC     | Relationship                                  |
| ------- | --------------------------------------------- |
| RFC-001 | Architecture mentions Host.Avalonia           |
| RFC-002 | Events displayed in timeline and inspector    |
| RFC-003 | Multi-script text rendering in language views |
| RFC-004 | Calendar display for tick→date conversion     |
| RFC-008 | Region topology for map rendering             |
| RFC-009 | Projectors provide materialized views         |
| RFC-010 | Causality chains for visualization            |
| RFC-012 | ECS worlds for debug inspection               |
| RFC-013 | GPU buffers for debug visualization           |

---

## 14. Appendix: Sample Fake World JSON

```json
{
  "name": "Example World",
  "currentTick": 42000,
  "regions": [
    {
      "regionId": "r_001",
      "name": "Northern Forest",
      "polygon": [
        [0, 0],
        [100, 0],
        [100, 100],
        [0, 100]
      ],
      "biomeType": "TemperateForest",
      "elevation": 342.5,
      "temperature": 15.2,
      "moisture": 0.65,
      "ownerStateId": "state_001",
      "dominantCultureId": "culture_001",
      "speciesIds": ["sp_wolf", "sp_deer", "sp_oak"]
    }
  ],
  "events": [
    {
      "eventId": "evt_001",
      "tick": 42000,
      "eventType": "ErosionEpochSummary",
      "domainLayer": "Geology",
      "entityType": "Region",
      "entityId": "r_001",
      "payload": { "totalMaterialMoved": 15234.5 },
      "hash": "abc123..."
    }
  ],
  "species": [],
  "cultures": [],
  "languages": []
}
```

---

## 15. Appendix: Quick Start

```bash
# 1. Create project
dotnet new avalonia.app -n SimWorld.Host.Avalonia

# 2. Add dependencies
dotnet add package CommunityToolkit.Mvvm

# 3. Create fake data
echo '{"name":"Test","currentTick":0,"regions":[],"events":[]}' > Resources/SampleData/fake_world.json

# 4. Run
dotnet run
```
