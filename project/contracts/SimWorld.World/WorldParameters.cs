namespace SimWorld.Abstractions;

/// <summary>
/// Parameters used when creating a new simulation world.
/// </summary>
public sealed record WorldParameters
{
    /// <summary>
    /// Seed used to initialize world generation. Must be greater than zero.
    /// </summary>
    public required int Seed { get; init; }

    /// <summary>
    /// Number of tectonic plates to create. Must be greater than or equal to four.
    /// </summary>
    public required int PlateCount { get; init; }

    /// <summary>
    /// Number of initial species to seed into the world. Must be at least one.
    /// </summary>
    public required int SpeciesCount { get; init; }
}
