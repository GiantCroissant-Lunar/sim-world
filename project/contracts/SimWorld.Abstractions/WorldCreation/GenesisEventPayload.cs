using System.Collections.Generic;
using SimWorld.Geology.Abstractions;
using SimWorld.Abstractions.Space;
using SimWorld.Time.Primitives;

namespace SimWorld.Abstractions.WorldCreation;

/// <summary>
/// The first event in any world's history.
/// </summary>
public record GenesisEventPayload
{
    public required long Seed { get; init; }
    public required string WorldName { get; init; }
    public required CanonicalScale CanonicalScale { get; init; }
    public required TerrainSourceKind TerrainSource { get; init; }
    public required int PlateCount { get; init; }
    public required int PrimordialLexemeCount { get; init; }
    public required SimulationPhase InitialPhase { get; init; }
    public required Dictionary<string, object> AdditionalParams { get; init; }
}
