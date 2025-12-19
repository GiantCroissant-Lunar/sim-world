using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Climate.Abstractions;

/// <summary>
/// Represents a climate zone within a region, categorized by Köppen classification.
/// </summary>
public record ClimateZone
{
    /// <summary>
    /// Unique identifier for the climate zone.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Region identifier this climate zone belongs to.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Köppen climate classification type.
    /// </summary>
    public required KoppenClassification Type { get; init; }

    /// <summary>
    /// Average temperature in degrees Celsius.
    /// </summary>
    public required float AvgTemp { get; init; }

    /// <summary>
    /// Annual rainfall in millimeters per year.
    /// </summary>
    public required float AnnualRainfall { get; init; }

    /// <summary>
    /// Simulation tick when this climate zone was last updated.
    /// </summary>
    public required CanonicalTick LastUpdated { get; init; }
}
