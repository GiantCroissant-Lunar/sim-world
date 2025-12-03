using System.Text.Json;

namespace SimWorld.Host.Abstractions.Models;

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
