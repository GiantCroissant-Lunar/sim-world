using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Space;
using SimWorld.Host.Abstractions;
using SimWorld.Host.Abstractions.Models;

namespace SimWorld.Window.Avalonia.Services;

public class FakeWorldStateReader : IWorldStateReader
{
    private readonly string _jsonPath;

    public FakeWorldStateReader(string jsonPath = "")
    {
        _jsonPath = jsonPath;
    }

    public Task<WorldSummary> GetWorldSummaryAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult(new WorldSummary(
            Id: worldId,
            Name: "Fake World",
            CurrentTick: 1000,
            EarliestTick: 0,
            LatestTick: 1000,
            RegionCount: 10,
            SpeciesCount: 5,
            CultureCount: 2,
            LanguageCount: 3,
            CreatedAt: DateTimeOffset.UtcNow
        ));
    }

    public Task<IReadOnlyList<RegionView>> GetRegionsAsync(string worldId, long tick, CancellationToken ct = default)
    {
        // Return empty list or some stub regions
        var regions = new List<RegionView>();
        // Add a fake region
        regions.Add(new RegionView(
            RegionId: "r_001",
            Name: "Fake Region",
            Polygon: new List<PointF> { new PointF(0, 0), new PointF(100, 0), new PointF(100, 100), new PointF(0, 100) },
            BiomeType: "Forest",
            Elevation: 100,
            Temperature: 20,
            Moisture: 0.5f,
            OwnerStateId: null,
            DominantCultureId: null,
            SpeciesIds: new List<string>()
        ));

        return Task.FromResult<IReadOnlyList<RegionView>>(regions);
    }

    public Task<IReadOnlyList<WorldEventView>> GetEventsAsync(
        string worldId,
        long fromTick,
        long toTick,
        EventFilter? filter = null,
        CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<WorldEventView>>(new List<WorldEventView>());
    }

    public Task<EntityDetails> GetEntityDetailsAsync(string entityId, long? atTick = null, CancellationToken ct = default)
    {
        return Task.FromResult(new EntityDetails(
            EntityId: entityId,
            EntityType: "Unknown",
            Properties: JsonDocument.Parse("{}"),
            Related: new List<RelatedEntity>(),
            RecentEvents: new List<WorldEventView>()
        ));
    }

    public Task<CausalChainView> GetCausalChainAsync(string eventId, CancellationToken ct = default)
    {
         return Task.FromResult(new CausalChainView(
            ChainId: "chain_0",
            RootEvent: new WorldEventView("e_0", 0, "Stub", "Core", "System", "sys", null, null, JsonDocument.Parse("{}"), "hash"),
            Nodes: new List<CausalChainNode>()
        ));
    }

    public Task<IReadOnlyList<SnapshotInfo>> GetSnapshotsAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<SnapshotInfo>>(new List<SnapshotInfo>());
    }

    public IAsyncEnumerable<WorldEventView> SubscribeToEventsAsync(string worldId, CancellationToken ct = default)
    {
        return EmptyAsyncEnumerable<WorldEventView>();
    }

    public Task<IReadOnlyList<EcsDomainInfo>> GetEcsDomainsAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<EcsDomainInfo>>(new List<EcsDomainInfo>());
    }

    public Task<EcsDomainTick> GetEcsDomainTickAsync(string worldId, string domainName, CancellationToken ct = default)
    {
         return Task.FromResult(new EcsDomainTick(domainName, 0, 1, SimulationPhase.Geological));
    }

    public Task<EcsDomainState> GetEcsDomainStateAsync(string worldId, string domainName, long? tick = null, CancellationToken ct = default)
    {
        return Task.FromResult(new EcsDomainState(domainName, tick ?? 0, 0, new Dictionary<string, int>(), new List<ArchetypeInfo>(), null));
    }

    public Task<MultiWorldSyncStatus> GetMultiWorldSyncStatusAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult(new MultiWorldSyncStatus(true, new Dictionary<string, long>(), new List<string>(), 0));
    }

    public Task<CanonicalScale> GetWorldScaleAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult(new CanonicalScale {
            LengthInMeters = 1000,
            WorldRadius = new CanonicalLength(6371),
            WorldExtent = CanonicalExtent.Centered(10000)
         });
    }

    public Task<SimulationPhase> GetCurrentPhaseAsync(string worldId, CancellationToken ct = default)
    {
         return Task.FromResult(SimulationPhase.Geological);
    }

    private static async IAsyncEnumerable<T> EmptyAsyncEnumerable<T>()
    {
        yield break;
        await Task.CompletedTask;
    }
}
