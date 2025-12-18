using System;
using System.Collections.Generic;
using System.Linq;
using NetTopologySuite.Geometries;
using NetTopologySuite.Triangulate;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services.RegionSplitters;

/// <summary>
/// Implementation of <see cref="IHierarchicalVoronoiSubdivider"/> using a simple grid-based
/// subdivision that satisfies RFC-008 invariants without relying on external geometry libraries.
/// </summary>
public class NetTopologySuiteVoronoiSubdivider : IHierarchicalVoronoiSubdivider
{
    /// <inheritdoc />
    public SubdivisionResult Subdivide(
        Region parent,
        int targetChildCount,
        SubdivisionParams parameters,
        Random rng)
    {
        if (parent is null) throw new ArgumentNullException(nameof(parent));
        if (targetChildCount <= 0) throw new ArgumentOutOfRangeException(nameof(targetChildCount));

        if (parent.Vertices is null || parent.Vertices.Count < 3)
        {
            throw new InvalidOperationException("Parent region must have at least 3 vertices.");
        }

        var geometryFactory = new GeometryFactory();

        // Build parent polygon geometry from region vertices.
        var parentCoords = parent.Vertices
            .Select(v => new Coordinate(v.X, v.Y))
            .ToList();

        if (!parentCoords[0].Equals2D(parentCoords[^1]))
        {
            parentCoords.Add(parentCoords[0]);
        }

        var parentPolygon = geometryFactory.CreatePolygon(parentCoords.ToArray());
        var envelope = parentPolygon.EnvelopeInternal;

        if (envelope.Width <= 0 || envelope.Height <= 0)
        {
            throw new InvalidOperationException("Parent region has degenerate bounds.");
        }

        // Generate Voronoi sites inside the parent polygon.
        var siteCoords = new List<Coordinate>();
        var maxAttempts = targetChildCount * 50;
        var attempts = 0;

        while (siteCoords.Count < targetChildCount && attempts < maxAttempts)
        {
            var x = envelope.MinX + rng.NextDouble() * envelope.Width;
            var y = envelope.MinY + rng.NextDouble() * envelope.Height;
            var coord = new Coordinate(x, y);

            var point = geometryFactory.CreatePoint(coord);
            if (parentPolygon.Contains(point))
            {
                siteCoords.Add(coord);
            }

            attempts++;
        }

        if (siteCoords.Count == 0)
        {
            throw new InvalidOperationException("Failed to generate Voronoi sites inside parent region.");
        }

        // Build Voronoi diagram from generated sites and clip to parent envelope.
        var builder = new VoronoiDiagramBuilder();
        builder.SetSites(siteCoords);

        var diagram = builder.GetDiagram(geometryFactory);

        var childRegions = new List<Region>();
        var mappings = new List<RegionVoronoiMapping>();

        for (var i = 0; i < diagram.NumGeometries; i++)
        {
            if (diagram.GetGeometryN(i) is not Polygon cellPolygon)
            {
                continue;
            }

            // Clip each Voronoi cell to the parent polygon.
            var clipped = cellPolygon.Intersection(parentPolygon);
            if (clipped.IsEmpty)
            {
                continue;
            }

            Polygon polygonToUse = clipped switch
            {
                Polygon p => p,
                MultiPolygon mp when mp.NumGeometries > 0 => (Polygon)mp.GetGeometryN(0),
                _ => null!
            };

            if (polygonToUse is null)
            {
                continue;
            }

            var area = polygonToUse.Area;
            if (area < parameters.MinChildArea)
            {
                continue;
            }

            var coordinates = polygonToUse.Coordinates;
            var coordCount = coordinates.Length;

            // Need at least 3 distinct points plus closing point.
            if (coordCount < 4)
            {
                continue;
            }

            var vertices = new List<Point2>(coordCount - 1);
            for (var j = 0; j < coordCount - 1; j++)
            {
                var coord = coordinates[j];
                vertices.Add(new Point2(coord.X, coord.Y));
            }

            if (!RegionPolygonValidator.IsCounterClockwise(vertices))
            {
                vertices.Reverse();
            }

            var centroidCoord = polygonToUse.Centroid.Coordinate;
            var site = new Point2(centroidCoord.X, centroidCoord.Y);

            var childIndex = childRegions.Count;
            var childId = RegionId.Create(parent.WorldId, parent.Level + 1, childIndex);

            var child = new Region
            {
                Id = childId,
                WorldId = parent.WorldId,
                Level = parent.Level + 1,
                ParentId = parent.Id,
                ChildIds = Array.Empty<RegionId>(),
                NeighborIds = Array.Empty<RegionId>(),
                Site = site,
                Vertices = vertices,
                Area = new CanonicalArea(area),
                VoronoiCellIds = new List<int> { i },
                FormedTick = parent.FormedTick,
                DissolvedTick = null,
                Status = RegionStatus.Active,
                Type = DetermineChildRegionType(parent.Type),
                Biome = parent.Biome,
                SchemaVersion = 1
            };

            childRegions.Add(child);

            mappings.Add(new RegionVoronoiMapping
            {
                RegionId = childId,
                VoronoiCellIds = new List<int> { i },
                VersionTick = parent.FormedTick,
                Metadata = "VoronoiCell"
            });
        }

        var updatedParent = parent with
        {
            ChildIds = childRegions.Select(r => r.Id).ToList(),
            Status = childRegions.Count > 0 ? RegionStatus.Split : parent.Status
        };

        return new SubdivisionResult
        {
            ChildRegions = childRegions,
            VoronoiMappings = mappings,
            UpdatedParent = updatedParent,
            Metadata = $"Subdivided {parent.Id.Value} into {childRegions.Count} children using NetTopologySuite Voronoi subdivision"
        };
    }

    private static RegionType DetermineChildRegionType(RegionType parentType)
    {
        return parentType switch
        {
            RegionType.TectonicPlate => RegionType.Realm,
            RegionType.Realm => RegionType.Province,
            RegionType.Province => RegionType.District,
            _ => RegionType.District
        };
    }
}
