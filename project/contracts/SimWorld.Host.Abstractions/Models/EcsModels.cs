using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Abstractions; // For SimulationPhase? No, check namespace.

namespace SimWorld.Host.Abstractions.Models;

public record EcsDomainInfo(
    string Name,
    string Description,
    IReadOnlyList<string> ComponentTypes,
    long EntityCount,
    int ArchetypeCount
);

public record EcsDomainTick(
    string DomainName,
    long CurrentTick,
    long TickRateYears,
    // SimulationPhase is likely in SimWorld.Abstractions
    SimWorld.Abstractions.SimulationPhase Phase
);

public record EcsDomainState(
    string DomainName,
    long Tick,
    long EntityCount,
    IReadOnlyDictionary<string, int> ComponentCounts,
    IReadOnlyList<ArchetypeInfo> Archetypes,
    JsonDocument? SampleEntities
);

public record ArchetypeInfo(
    int ArchetypeId,
    IReadOnlyList<string> ComponentTypes,
    int EntityCount
);

public record MultiWorldSyncStatus(
    bool IsSynchronized,
    IReadOnlyDictionary<string, long> DomainTicks,
    IReadOnlyList<string> PendingSyncDomains,
    long? LastSyncTick
);
