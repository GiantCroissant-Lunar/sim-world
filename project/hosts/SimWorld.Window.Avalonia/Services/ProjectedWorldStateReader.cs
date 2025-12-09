using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Space;
using SimWorld.Host.Abstractions;
using SimWorld.Host.Abstractions.Models;

namespace SimWorld.Window.Avalonia.Services;

/// <summary>
/// World state reader backed by domain services and projectors.
/// Connects the Avalonia UI to the core simulation.
/// </summary>
public class ProjectedWorldStateReader : IWorldStateReader
{
    private readonly IEventStore _eventStore;
    private readonly IWorldRepository _worldRepository;
    private readonly IRegionRepository _regionRepository;

    public ProjectedWorldStateReader(
        IEventStore eventStore,
        IWorldRepository worldRepository,
        IRegionRepository regionRepository)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _worldRepository = worldRepository ?? throw new ArgumentNullException(nameof(worldRepository));
        _regionRepository = regionRepository ?? throw new ArgumentNullException(nameof(regionRepository));
    }

    public async Task<WorldSummary> GetWorldSummaryAsync(string worldId, CancellationToken ct = default)
    {
        var world = await _worldRepository.GetById(worldId, ct);
        if (world is null)
        {
            return new WorldSummary(
                Id: worldId,
                Name: "Unknown",
                CurrentTick: 0,
                EarliestTick: 0,
                LatestTick: 0,
                RegionCount: 0,
                SpeciesCount: 0,
                CultureCount: 0,
                LanguageCount: 0,
                CreatedAt: DateTimeOffset.UtcNow
            );
        }

        var regions = await _regionRepository.GetByWorldIdAsync(worldId, ct);

        return new WorldSummary(
            Id: world.Id,
            Name: world.Id,
            CurrentTick: world.CurrentTick,
            EarliestTick: 0,
            LatestTick: world.CurrentTick,
            RegionCount: regions.Count,
            SpeciesCount: 0,
            CultureCount: 0,
            LanguageCount: 0,
            CreatedAt: DateTimeOffset.FromUnixTimeSeconds(world.CreatedAt)
        );
    }

    public async Task<IReadOnlyList<RegionView>> GetRegionsAsync(string worldId, long tick, CancellationToken ct = default)
    {
        var regions = await _regionRepository.GetByWorldIdAsync(worldId, ct);

        return regions
            .Where(r => r.FormedTick.Value <= tick && (r.DissolvedTick is null || r.DissolvedTick.Value.Value > tick))
            .Select(r => new RegionView(
                RegionId: r.Id.Value,
                Name: r.Id.Value,
                Polygon: r.Vertices.Select(v => new PointF((float)v.X, (float)v.Y)).ToList(),
                BiomeType: r.Biome ?? "Unknown",
                Elevation: 0,
                Temperature: 0,
                Moisture: 0,
                OwnerStateId: null,
                DominantCultureId: null,
                SpeciesIds: new List<string>()
            ))
            .ToList();
    }

    public async Task<IReadOnlyList<WorldEventView>> GetEventsAsync(
        string worldId,
        long fromTick,
        long toTick,
        EventFilter? filter = null,
        CancellationToken ct = default)
    {
        var query = new EventQuery
        {
            WorldId = worldId,
            FromTick = fromTick,
            ToTick = toTick,
            DomainLayer = filter?.DomainLayers?.FirstOrDefault(),
            EventTypes = filter?.EventTypes
        };

        var events = await _eventStore.QueryEvents(query, ct);

        return events.Select(e => new WorldEventView(
            EventId: e.Id,
            Tick: e.Tick,
            EventType: e.EventType,
            DomainLayer: e.DomainLayer,
            EntityType: e.EntityType,
            EntityId: e.EntityId,
            CausalEventId: e.CausalEventId,
            CausalChainId: e.CausalChainId,
            Payload: e.Payload,
            Hash: e.Hash
        )).ToList();
    }

    public async Task<EntityDetails> GetEntityDetailsAsync(string entityId, long? atTick = null, CancellationToken ct = default)
    {
        var region = await _regionRepository.GetByIdAsync(entityId, ct);
        if (region is not null)
        {
            var props = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                type = region.Type.ToString(),
                biome = region.Biome,
                area = region.Area.Value,
                formedTick = region.FormedTick.Value
            }));

            return new EntityDetails(
                EntityId: entityId,
                EntityType: "Region",
                Properties: props,
                Related: region.NeighborIds.Select(n => new RelatedEntity(n.Value, n.Value, "Region", "neighbor")).ToList(),
                RecentEvents: new List<WorldEventView>()
            );
        }

        return new EntityDetails(
            EntityId: entityId,
            EntityType: "Unknown",
            Properties: JsonDocument.Parse("{}"),
            Related: new List<RelatedEntity>(),
            RecentEvents: new List<WorldEventView>()
        );
    }

    public async Task<CausalChainView> GetCausalChainAsync(string eventId, CancellationToken ct = default)
    {
        var query = new EventQuery { WorldId = "*" };
        var allEvents = await _eventStore.QueryEvents(query, ct);

        var targetEvent = allEvents.FirstOrDefault(e => e.Id == eventId);
        if (targetEvent is null)
        {
            return new CausalChainView(
                ChainId: "unknown",
                RootEvent: new WorldEventView(eventId, 0, "Unknown", "Unknown", "Unknown", "", null, null, JsonDocument.Parse("{}"), ""),
                Nodes: new List<CausalChainNode>()
            );
        }

        var chainId = targetEvent.CausalChainId ?? eventId;
        var chainEvents = allEvents.Where(e => e.CausalChainId == chainId).ToList();
        var root = chainEvents.FirstOrDefault(e => e.CausalEventId is null) ?? targetEvent;
        var rootView = ToEventView(root);

        var nodes = BuildCausalTree(chainEvents, root.Id);

        return new CausalChainView(ChainId: chainId, RootEvent: rootView, Nodes: nodes);
    }

    private List<CausalChainNode> BuildCausalTree(List<WorldEvent> events, string parentId)
    {
        var children = events.Where(e => e.CausalEventId == parentId).ToList();
        return children.Select(e => new CausalChainNode(
            Event: ToEventView(e),
            Children: BuildCausalTree(events, e.Id)
        )).ToList();
    }

    public Task<IReadOnlyList<SnapshotInfo>> GetSnapshotsAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<SnapshotInfo>>(new List<SnapshotInfo>());
    }

    public async IAsyncEnumerable<WorldEventView> SubscribeToEventsAsync(
        string worldId,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await Task.CompletedTask;
        yield break;
    }

    public Task<IReadOnlyList<EcsDomainInfo>> GetEcsDomainsAsync(string worldId, CancellationToken ct = default)
    {
        var domains = new List<EcsDomainInfo>
        {
            new("Physical", "Geology, Climate, Hydrology", new List<string> { "Heightfield", "ClimateCell" }, 0, 0),
            new("Eco", "Species, Populations", new List<string> { "Population", "Species" }, 0, 0),
            new("SocioCultural", "Culture, Language, Settlement", new List<string> { "Culture", "Language" }, 0, 0)
        };
        return Task.FromResult<IReadOnlyList<EcsDomainInfo>>(domains);
    }

    public async Task<EcsDomainTick> GetEcsDomainTickAsync(string worldId, string domainName, CancellationToken ct = default)
    {
        var world = await _worldRepository.GetById(worldId, ct);
        var tick = world?.CurrentTick ?? 0;
        var tickRate = domainName switch
        {
            "Physical" => 1,
            "Eco" => 10,
            "SocioCultural" => 100,
            _ => 1
        };
        return new EcsDomainTick(domainName, tick, tickRate, SimulationPhase.Geological);
    }

    public Task<EcsDomainState> GetEcsDomainStateAsync(
        string worldId,
        string domainName,
        long? tick = null,
        CancellationToken ct = default)
    {
        return Task.FromResult(new EcsDomainState(
            DomainName: domainName,
            Tick: tick ?? 0,
            EntityCount: 0,
            ComponentCounts: new Dictionary<string, int>(),
            Archetypes: new List<ArchetypeInfo>(),
            SampleEntities: null
        ));
    }

    public Task<MultiWorldSyncStatus> GetMultiWorldSyncStatusAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult(new MultiWorldSyncStatus(
            IsSynchronized: true,
            DomainTicks: new Dictionary<string, long>(),
            PendingSyncDomains: new List<string>(),
            LastSyncTick: 0
        ));
    }

    public Task<CanonicalScale> GetWorldScaleAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult(WorldScalePresets.EarthLike);
    }

    public async Task<SimulationPhase> GetCurrentPhaseAsync(string worldId, CancellationToken ct = default)
    {
        var world = await _worldRepository.GetById(worldId, ct);
        return ParsePhase(world?.CurrentPhase);
    }

    private static SimulationPhase ParsePhase(string? phase) => phase switch
    {
        "Geological" => SimulationPhase.Geological,
        "Biological" => SimulationPhase.Biological,
        "Cultural" => SimulationPhase.Cultural,
        _ => SimulationPhase.Geological
    };

    private static WorldEventView ToEventView(WorldEvent e) => new(
        EventId: e.Id,
        Tick: e.Tick,
        EventType: e.EventType,
        DomainLayer: e.DomainLayer,
        EntityType: e.EntityType,
        EntityId: e.EntityId,
        CausalEventId: e.CausalEventId,
        CausalChainId: e.CausalChainId,
        Payload: e.Payload,
        Hash: e.Hash
    );
}
