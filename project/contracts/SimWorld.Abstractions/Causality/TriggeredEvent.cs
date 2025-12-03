using System.Text.Json;

namespace SimWorld.Abstractions.Causality;

/// <summary>
/// Represents an event that was triggered by a causality rule evaluation.
/// </summary>
public sealed record TriggeredEvent
{
    /// <summary>
    /// The causality rule that triggered this event.
    /// </summary>
    public required CausalityRule Rule { get; init; }

    /// <summary>
    /// The type of event to be emitted.
    /// </summary>
    public required string EventType { get; init; }

    /// <summary>
    /// The domain layer for the emitted event.
    /// </summary>
    public required string DomainLayer { get; init; }

    /// <summary>
    /// The type of entity affected by the event.
    /// </summary>
    public required string EntityType { get; init; }

    /// <summary>
    /// The ID of the entity affected by the event.
    /// </summary>
    public required string EntityId { get; init; }

    /// <summary>
    /// The payload data for the triggered event.
    /// </summary>
    public required JsonDocument Payload { get; init; }

    /// <summary>
    /// Number of ticks to delay before emitting this event.
    /// </summary>
    public required int DelayTicks { get; init; }

    /// <summary>
    /// The ID of the event that caused this triggered event.
    /// </summary>
    public required string CausalEventId { get; init; }

    /// <summary>
    /// The chain ID grouping this event with related causal events.
    /// </summary>
    public required string CausalChainId { get; init; }

    /// <summary>
    /// The current depth in the causal chain.
    /// </summary>
    public required int ChainDepth { get; init; }
}
