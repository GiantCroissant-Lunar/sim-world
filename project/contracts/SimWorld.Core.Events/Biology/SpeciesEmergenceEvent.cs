using SimWorld.Abstractions;
using SimWorld.Abstractions.Biology;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Space;
using SimWorld.Time;

namespace SimWorld.Core.Events.Biology;

/// <summary>
/// Event emitted when a new species emerges in the world.
/// Includes the primordial "true name" assigned at emergence.
/// </summary>
public record SpeciesEmergenceEvent
{
    /// <summary>
    /// Type of species that emerged.
    /// </summary>
    public required SpeciesType Type { get; init; }

    /// <summary>
    /// Primordial "true name" for this species.
    /// Generated before any culture exists.
    /// Example: "Eldar" (Star-people).
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Semantic meaning of the primordial name.
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Physical characteristics of the species at emergence.
    /// </summary>
    public required SpeciesCharacteristics Characteristics { get; init; }

    /// <summary>
    /// Behavioral traits of the species at emergence.
    /// </summary>
    public required SpeciesBehavior Behavior { get; init; }

    /// <summary>
    /// Habitat preferences of the species.
    /// </summary>
    public required List<string> PreferredHabitats { get; init; }

    /// <summary>
    /// Whether this species is intelligent/capable of culture.
    /// </summary>
    public required bool IsIntelligent { get; init; }

    /// <summary>
    /// Optional scientific classification of the species.
    /// </summary>
    public SpeciesClassification Classification { get; init; } = new();
}
