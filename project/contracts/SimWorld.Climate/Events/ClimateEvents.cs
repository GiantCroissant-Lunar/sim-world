namespace SimWorld.Climate.Events;

/// <summary>
/// Climate domain event type constants.
/// Defines all domain-specific event types for the Climate domain per RFC-022 domain-sliced organization.
/// </summary>
public static class ClimateEventTypes
{
    /// <summary>
    /// Ice age beginning triggered by temperature thresholds.
    /// Domain: Climate, Entity: World
    /// </summary>
    public const string IceAgeStart = "IceAgeStart";

    /// <summary>
    /// Ice age ending.
    /// Domain: Climate, Entity: World
    /// </summary>
    public const string IceAgeEnd = "IceAgeEnd";

    /// <summary>
    /// Region shifting from habitable to arid.
    /// Domain: Climate, Entity: Region
    /// </summary>
    public const string Desertification = "Desertification";

    /// <summary>
    /// Climate zone changed for a region.
    /// Domain: Climate, Entity: Region
    /// </summary>
    public const string ClimateZoneChanged = "ClimateZoneChanged";

    /// <summary>
    /// Warming period begins.
    /// Domain: Climate, Entity: World
    /// </summary>
    public const string WarmingPeriodStart = "WarmingPeriodStart";

    /// <summary>
    /// Warming period ends.
    /// Domain: Climate, Entity: World
    /// </summary>
    public const string WarmingPeriodEnd = "WarmingPeriodEnd";

    /// <summary>
    /// Climate band shifted geographically.
    /// Domain: Climate, Entity: ClimateBand
    /// </summary>
    public const string ClimateBandShifted = "ClimateBandShifted";
}

/// <summary>
/// Event payload for ice age start event.
/// </summary>
public record IceAgeStartedPayload
{
    /// <summary>
    /// Average global temperature at ice age start.
    /// </summary>
    public required double GlobalTemperature { get; init; }

    /// <summary>
    /// Percentage of world surface covered by ice.
    /// </summary>
    public required double IceCoverage { get; init; }

    /// <summary>
    /// Estimated duration in ticks if known.
    /// </summary>
    public long? EstimatedDurationTicks { get; init; }
}

/// <summary>
/// Event payload for ice age end event.
/// </summary>
public record IceAgeEndedPayload
{
    /// <summary>
    /// Average global temperature at ice age end.
    /// </summary>
    public required double GlobalTemperature { get; init; }

    /// <summary>
    /// Total duration of the ice age in ticks.
    /// </summary>
    public required long DurationTicks { get; init; }
}

/// <summary>
/// Event payload for desertification event.
/// </summary>
public record DesertificationPayload
{
    /// <summary>
    /// ID of the affected region.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Previous climate classification.
    /// </summary>
    public required string PreviousClimate { get; init; }

    /// <summary>
    /// New climate classification (arid/desert).
    /// </summary>
    public required string NewClimate { get; init; }

    /// <summary>
    /// Cause of desertification (e.g., "climate_shift", "deforestation").
    /// </summary>
    public string? Cause { get; init; }
}

/// <summary>
/// Event payload for climate zone change event.
/// </summary>
public record ClimateZoneChangedPayload
{
    /// <summary>
    /// ID of the affected region.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Previous Köppen climate classification.
    /// </summary>
    public required string PreviousZone { get; init; }

    /// <summary>
    /// New Köppen climate classification.
    /// </summary>
    public required string NewZone { get; init; }

    /// <summary>
    /// Temperature change that triggered the shift.
    /// </summary>
    public double? TemperatureChange { get; init; }

    /// <summary>
    /// Precipitation change that triggered the shift.
    /// </summary>
    public double? PrecipitationChange { get; init; }
}

/// <summary>
/// Event payload for climate band shift event.
/// </summary>
public record ClimateBandShiftedPayload
{
    /// <summary>
    /// Climate band identifier.
    /// </summary>
    public required string BandId { get; init; }

    /// <summary>
    /// Direction of shift (e.g., "north", "south").
    /// </summary>
    public required string ShiftDirection { get; init; }

    /// <summary>
    /// Magnitude of shift in canonical length units.
    /// </summary>
    public required double ShiftMagnitude { get; init; }

    /// <summary>
    /// Regions affected by this shift.
    /// </summary>
    public IReadOnlyList<string>? AffectedRegionIds { get; init; }
}
