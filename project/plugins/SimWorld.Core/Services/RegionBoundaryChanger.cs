using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Core.Services;

/// <summary>
/// Concrete implementation of IRegionBoundaryChanger for changing region boundaries.
/// </summary>
public class RegionBoundaryChanger : IRegionBoundaryChanger
{
    /// <inheritdoc />
    public BoundaryChangeResult ChangeBoundary(string boundaryId, IReadOnlyList<Point2> newEdgeVertices, string cause)
    {
        // Create updated boundary
        var updatedBoundary = new RegionBoundary
        {
            Id = boundaryId,
            FromRegionId = ExtractRegionIdFromBoundaryId(boundaryId, 0),
            ToRegionId = ExtractRegionIdFromBoundaryId(boundaryId, 1),
            EdgeVertices = newEdgeVertices,
            Length = new CanonicalLength(CalculateEdgeLength(newEdgeVertices)),
            Type = DetermineBoundaryTypeFromCause(cause),
            FormedTick = new CanonicalTick(DateTime.UtcNow.Ticks),
            DissolvedTick = null
        };

        // Calculate area transferred (simplified)
        var areaTransferred = CalculateAreaTransferred(newEdgeVertices);

        // Determine affected regions
        var affectedRegions = new List<RegionId>
        {
            updatedBoundary.FromRegionId,
            updatedBoundary.ToRegionId
        };

        return new BoundaryChangeResult
        {
            UpdatedBoundary = updatedBoundary,
            AffectedRegions = affectedRegions,
            AreaTransferred = areaTransferred,
            Metadata = $"Changed boundary {boundaryId} due to {cause}"
        };
    }

    /// <summary>
    /// Extracts region ID from boundary ID.
    /// </summary>
    private RegionId ExtractRegionIdFromBoundaryId(string boundaryId, int index)
    {
        // Boundary ID format: "boundary_region1_region2"
        var parts = boundaryId.Split('_');
        if (parts.Length >= 3 && index < 2)
        {
            return new RegionId(parts[1 + index]);
        }
        return new RegionId($"region_unknown_{index}");
    }

    /// <summary>
    /// Determines boundary type from cause.
    /// </summary>
    private BoundaryType DetermineBoundaryTypeFromCause(string cause)
    {
        return cause.ToLower() switch
        {
            "erosion" => BoundaryType.Natural,
            "sea level rise" => BoundaryType.Coastline,
            "political unification" => BoundaryType.Political,
            "flooding" => BoundaryType.Natural,
            "tectonic activity" => BoundaryType.TectonicDivergent,
            _ => BoundaryType.Internal
        };
    }

    /// <summary>
    /// Calculates edge length.
    /// </summary>
    private double CalculateEdgeLength(IReadOnlyList<Point2> vertices)
    {
        if (vertices.Count < 2) return 0;

        double length = 0;
        for (int i = 1; i < vertices.Count; i++)
        {
            var dx = vertices[i].X - vertices[i - 1].X;
            var dy = vertices[i].Y - vertices[i - 1].Y;
            length += Math.Sqrt(dx * dx + dy * dy);
        }

        return length;
    }

    /// <summary>
    /// Calculates area transferred (simplified).
    /// </summary>
    private double CalculateAreaTransferred(IReadOnlyList<Point2> newEdgeVertices)
    {
        // This is a simplified calculation
        // In a real implementation, this would calculate the actual area difference
        // between the old and new boundary configurations

        // For now, return a small positive or negative value based on edge length
        var edgeLength = CalculateEdgeLength(newEdgeVertices);
        return edgeLength * 0.1; // Arbitrary scaling factor
    }
}
