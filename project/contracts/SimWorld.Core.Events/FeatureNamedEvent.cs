using SimWorld.Abstractions;
using SimWorld.Time;

namespace SimWorld.Core.Events;

/// <summary>
/// Event emitted when a culture gives a name to a terrain feature or species.
/// Tracks the cultural naming process and its relationship to primordial names.
/// </summary>
public record FeatureNamedEvent
{
    /// <summary>
    /// ID of the culture giving the name.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// ID of the entity being named (terrain feature or species).
    /// </summary>
    public required string EntityId { get; init; }

    /// <summary>
    /// Type of entity being named (terrain or species).
    /// </summary>
    public required string EntityType { get; init; }

    /// <summary>
    /// The cultural name given to the entity.
    /// </summary>
    public required string CulturalName { get; init; }

    /// <summary>
    /// The primordial name that this cultural name derives from.
    /// </summary>
    public required string DerivedFrom { get; init; }

    /// <summary>
    /// Local meaning or interpretation of the cultural name.
    /// </summary>
    public required string LocalMeaning { get; init; }
}
