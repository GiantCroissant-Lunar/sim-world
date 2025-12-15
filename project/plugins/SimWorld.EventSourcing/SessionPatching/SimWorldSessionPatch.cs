using System;
using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Storage;

namespace SimWorld.EventSourcing;

public sealed record SimWorldSessionPatch
{
    public required int SchemaVersion { get; init; }

    public required Guid PatchId { get; init; }

    public Guid? SessionId { get; init; }

    public required string WorldId { get; init; }

    public required SimWorldAnchor Anchor { get; init; }

    public required IReadOnlyList<DomainHead> EndDomainHeads { get; init; }

    public required IReadOnlyList<SimWorldDomainPatch> DomainPatches { get; init; }

    public DateTimeOffset? ExportedAt { get; init; }
}

public sealed record SimWorldAnchor
{
    public required string WorldId { get; init; }

    public required long CanonicalTick { get; init; }

    public required IReadOnlyList<DomainHead> DomainHeads { get; init; }
}

public sealed record SimWorldDomainPatch
{
    public required string DomainLayer { get; init; }

    public required IReadOnlyList<SimWorldPatchEvent> Events { get; init; }
}

public sealed record SimWorldPatchEvent
{
    public required int SchemaVersion { get; init; }

    public required long Tick { get; init; }

    public required string EventType { get; init; }

    public required string DomainLayer { get; init; }

    public required string EntityType { get; init; }

    public required string EntityId { get; init; }

    public required JsonElement Payload { get; init; }

    public required string? PreviousHash { get; init; }

    public required string Hash { get; init; }

    public string? CausalEventId { get; init; }

    public string? CausalChainId { get; init; }

    public string? Description { get; init; }

    public int? SignificanceScore { get; init; }
}
