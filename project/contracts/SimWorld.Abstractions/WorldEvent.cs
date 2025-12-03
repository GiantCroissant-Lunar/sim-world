using System;
using System.Collections.Generic;
using System.Text.Json;

namespace SimWorld.Abstractions;

/// <summary>
/// Immutable record of a world change in Sim-World, hash-chained for integrity.
/// </summary>
public sealed record WorldEvent
{
    /// <summary>
    /// Unique identifier for this event.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Identifier of the world this event belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Event schema version used for evolution and migrations. Starts at 1.
    /// </summary>
    public required int SchemaVersion { get; init; }

    /// <summary>
    /// Canonical simulation tick when this event occurred.
    /// </summary>
    public required long Tick { get; init; }

    /// <summary>
    /// Real-world timestamp when the event was recorded.
    /// </summary>
    public required DateTimeOffset RecordedAt { get; init; }

    /// <summary>
    /// Type of event (for example, "Genesis", "SoundShift", "Speciation").
    /// </summary>
    public required string EventType { get; init; }

    /// <summary>
    /// Domain layer that owns this event (for example, "World", "Geology", "Language").
    /// </summary>
    public required string DomainLayer { get; init; }

    /// <summary>
    /// Type of the target entity (for example, "World", "Language", "Species", "Region").
    /// </summary>
    public required string EntityType { get; init; }

    /// <summary>
    /// Identifier of the target entity within its collection.
    /// </summary>
    public required string EntityId { get; init; }

    /// <summary>
    /// Event-specific payload data. Must be serialized using canonical JSON for hashing.
    /// </summary>
    public required JsonDocument Payload { get; init; }

    /// <summary>
    /// Hash of the previous event in the chain for this world and domain layer, or <c>null</c> for genesis events.
    /// </summary>
    public required string? PreviousHash { get; init; }

    /// <summary>
    /// SHA256 hash of this event's canonical representation.
    /// </summary>
    public required string Hash { get; init; }

    /// <summary>
    /// Identifier of the immediate upstream event that caused this event, if any.
    /// </summary>
    public string? CausalEventId { get; init; }

    /// <summary>
    /// Identifier grouping related events into a causal chain, if any.
    /// </summary>
    public string? CausalChainId { get; init; }

    /// <summary>
    /// Human-readable description of this event.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Optional significance score (1-10) used for filtering and significance policies.
    /// </summary>
    public int? SignificanceScore { get; init; }

    /// <summary>
    /// Optional cultural calendar representations of the tick.
    /// Key = calendarId, Value = formatted date string in that calendar.
    /// </summary>
    public IReadOnlyDictionary<string, string>? CalendarReferences { get; init; }
}
