using System;
using System.Text.Json;
using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Storage-specific DTO for persisting <see cref="SimWorld.Abstractions.WorldEvent"/>
/// documents in the ArangoDB <c>events</c> collection.
/// </summary>
[CollectionProperty(CollectionName = "events")]
public sealed class ArangoWorldEventDocument
{
    public string Id { get; set; } = string.Empty;

    public string WorldId { get; set; } = string.Empty;

    public int SchemaVersion { get; set; }

    public long Tick { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string DomainLayer { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public string EntityId { get; set; } = string.Empty;

    public string Payload { get; set; } = "{}";

    public string? PreviousHash { get; set; }

    public string Hash { get; set; } = string.Empty;

    public string? CausalEventId { get; set; }

    public string? CausalChainId { get; set; }

    public string? Description { get; set; }

    public int? SignificanceScore { get; set; }
}
