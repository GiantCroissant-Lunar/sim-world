using SimWorld.Abstractions.Settlement;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Settlement;

/// <summary>
/// Domain-level settlement aggregate.
/// </summary>
public sealed record Settlement
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required SettlementType Type { get; init; }
    public required string RegionId { get; init; }
    public required string DominantCultureId { get; init; }
    public string? ControllingStateId { get; init; }
    public required long Population { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public required double Elevation { get; init; }
    public required long FoundedTick { get; init; }
    public long? EndTick { get; init; }
    public required bool IsCapital { get; init; }
    public IReadOnlyList<PopulationHistoryEntry> PopulationHistory { get; init; } = Array.Empty<PopulationHistoryEntry>();
    public required long CarryingCapacity { get; init; }
    public required double GrowthRate { get; init; }
    public required double Prosperity { get; init; }
    public IReadOnlyList<string> TradeRouteIds { get; init; } = Array.Empty<string>();
    public string? Notes { get; init; }
    public int SchemaVersion { get; init; } = 1;
}
