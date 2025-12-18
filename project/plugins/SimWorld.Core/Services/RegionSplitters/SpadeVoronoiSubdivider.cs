using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;
using Spade;
using Spade.Advanced.Voronoi;
using Spade.Primitives;

namespace SimWorld.Core.Services.RegionSplitters;

public sealed class SpadeVoronoiSubdivider : IHierarchicalVoronoiSubdivider
{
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

        var vertices = parent.Vertices;
        var clipVertices = new List<Point2<double>>(vertices.Count);
        for (var i = 0; i < vertices.Count; i++)
        {
            var v = vertices[i];
            clipVertices.Add(new Point2<double>(v.X, v.Y));
        }

        if (!RegionPolygonValidator.IsCounterClockwise(vertices))
        {
            clipVertices.Reverse();
        }

        var domain = new ClipPolygon(clipVertices);

        var generatorPoints = GenerateSites(parent, targetChildCount, rng);

        if (parameters.UseLloydRelaxation && parameters.LloydIterations > 0)
        {
            generatorPoints = CentroidalVoronoiRelaxation
                .RelaxPoints(generatorPoints, domain, iterations: parameters.LloydIterations, step: 1.0)
                .ToList();
        }

        var triangulation = new DelaunayTriangulation<Point2<double>, int, int, int, LastUsedVertexHintGenerator<double>>();
        foreach (var p in generatorPoints)
        {
            triangulation.Insert(p);
        }

        var diagram = ClippedVoronoiBuilder.ClipToPolygon<Point2<double>, int, int, int, LastUsedVertexHintGenerator<double>>(triangulation, domain);

        var childRegions = new List<Region>();
        var mappings = new List<RegionVoronoiMapping>();

        for (var i = 0; i < diagram.Cells.Count; i++)
        {
            var cell = diagram.Cells[i];
            var poly = cell.Polygon;
            if (poly.Count < 3)
            {
                continue;
            }

            var vertexList = new List<Point2>(poly.Count);
            for (var j = 0; j < poly.Count; j++)
            {
                var p = poly[j];
                vertexList.Add(new Point2(p.X, p.Y));
            }

            if (!RegionPolygonValidator.IsCounterClockwise(vertexList))
            {
                vertexList.Reverse();
            }

            var area = RegionPolygonValidator.CalculatePolygonArea(vertexList);
            if (area < parameters.MinChildArea)
            {
                continue;
            }

            var centroid = ComputeCentroid(poly);
            var site = new Point2(centroid.X, centroid.Y);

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
                Vertices = vertexList,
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

        if (childRegions.Count == 0)
        {
            var fallback = new NetTopologySuiteVoronoiSubdivider();
            return fallback.Subdivide(parent, targetChildCount, parameters, rng);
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
            Metadata = $"Subdivided {parent.Id.Value} into {childRegions.Count} children using Spade Voronoi subdivision"
        };
    }

    private static List<Point2<double>> GenerateSites(Region parent, int targetChildCount, Random rng)
    {
        var vertices = parent.Vertices;
        var minX = vertices[0].X;
        var maxX = vertices[0].X;
        var minY = vertices[0].Y;
        var maxY = vertices[0].Y;

        for (var i = 1; i < vertices.Count; i++)
        {
            var v = vertices[i];
            if (v.X < minX) minX = v.X;
            if (v.X > maxX) maxX = v.X;
            if (v.Y < minY) minY = v.Y;
            if (v.Y > maxY) maxY = v.Y;
        }

        if (maxX <= minX || maxY <= minY)
        {
            throw new InvalidOperationException("Parent region has degenerate bounds.");
        }

        var result = new List<Point2<double>>(targetChildCount);
        for (var i = 0; i < targetChildCount; i++)
        {
            var x = minX + rng.NextDouble() * (maxX - minX);
            var y = minY + rng.NextDouble() * (maxY - minY);
            result.Add(new Point2<double>(x, y));
        }

        return result;
    }

    private static Point2<double> ComputeCentroid(IReadOnlyList<Point2<double>> polygon)
    {
        double sumX = 0;
        double sumY = 0;

        for (var i = 0; i < polygon.Count; i++)
        {
            sumX += polygon[i].X;
            sumY += polygon[i].Y;
        }

        var n = polygon.Count;
        return new Point2<double>(sumX / n, sumY / n);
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
