using System.Collections.Generic;

namespace SimWorld.Host.Abstractions.Models;

public record struct PointF(float X, float Y);

public record RegionView(
    string RegionId,
    string Name,
    IReadOnlyList<PointF> Polygon,  // For rendering
    string BiomeType,
    float Elevation,
    float Temperature,
    float Moisture,
    string? OwnerStateId,
    string? DominantCultureId,
    IReadOnlyList<string> SpeciesIds
);
