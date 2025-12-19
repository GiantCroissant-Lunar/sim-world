using System.Collections.Generic;
using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.WorldCreation;

/// <summary>
/// Payload for the Genesis event emitted during world creation (RFC-020).
/// Mirrors the existing SimWorld.Abstractions.WorldCreation.GenesisEventPayload shape.
/// </summary>
public sealed record GenesisEventPayload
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
