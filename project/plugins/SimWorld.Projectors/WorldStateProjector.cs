using System;
using System.Text.Json;
using SimWorld.Abstractions;

namespace SimWorld.Projectors;

/// <summary>
/// Projects world-level events (Genesis, EpochStart, PhaseTransition)
/// into an in-memory representation of the current world state.
/// </summary>
public sealed class WorldStateProjector : IProjector
{
    /// <summary>
    /// Gets the world identifier associated with this projector's state.
    /// </summary>
    public string? WorldId { get; private set; }

    /// <summary>
    /// Gets the latest tick that has been applied to this projector.
    /// </summary>
    public long CurrentTick { get; private set; }

    /// <summary>
    /// Gets the current simulation phase for the world.
    /// </summary>
    public string? CurrentPhase { get; private set; }

    /// <summary>
    /// Gets the name of the current epoch for the world, if any.
    /// </summary>
    public string? CurrentEpochName { get; private set; }

    /// <summary>
    /// Applies a world event to the projector's internal state.
    /// </summary>
    /// <param name="event">The event to apply.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="event"/> is <c>null</c>.</exception>
    public void Apply(WorldEvent @event)
    {
        if (@event is null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        if (WorldId is null)
        {
            WorldId = @event.WorldId;
        }

        CurrentTick = @event.Tick;

        switch (@event.EventType)
        {
            case "Genesis":
                ApplyGenesis(@event);
                break;
            case "EpochStart":
                ApplyEpochStart(@event);
                break;
            case "PhaseTransition":
                ApplyPhaseTransition(@event);
                break;
        }
    }

    private void ApplyGenesis(WorldEvent @event)
    {
        // Initialize default world phase on genesis if it has not been set yet.
        if (string.IsNullOrEmpty(CurrentPhase))
        {
            CurrentPhase = "Geological";
        }
    }

    private void ApplyEpochStart(WorldEvent @event)
    {
        var root = @event.Payload.RootElement;
        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("Name", out var nameProperty) &&
            nameProperty.ValueKind == JsonValueKind.String)
        {
            CurrentEpochName = nameProperty.GetString();
        }
    }

    private void ApplyPhaseTransition(WorldEvent @event)
    {
        var root = @event.Payload.RootElement;
        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("NewPhase", out var phaseProperty) &&
            phaseProperty.ValueKind == JsonValueKind.String)
        {
            CurrentPhase = phaseProperty.GetString();
        }
    }
}
