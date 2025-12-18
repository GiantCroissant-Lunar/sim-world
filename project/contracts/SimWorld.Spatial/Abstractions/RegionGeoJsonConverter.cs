using System;
using System.Collections.Generic;
using System.Text.Json;

namespace SimWorld.Spatial.Abstractions;

public static class RegionGeoJsonConverter
{
    public static string ToGeoJsonFeature(Region region, CanonicalScale scale)
    {
        var coordinates = new List<double[]>();

        for (int i = 0; i < region.Vertices.Count; i++)
        {
            var v = region.Vertices[i];
            var (lat, lon) = CanonicalSpatialConversions.CluToLatLon(v.X, v.Y, scale);
            coordinates.Add(new[] { lon, lat });
        }

        if (coordinates.Count > 0)
        {
            var first = coordinates[0];
            coordinates.Add(new[] { first[0], first[1] });
        }

        var feature = new
        {
            type = "Feature",
            properties = new
            {
                id = region.Id.Value,
                name = region.Id.Value,
                type = region.Type.ToString()
            },
            geometry = new
            {
                type = "Polygon",
                coordinates = new[] { coordinates }
            }
        };

        return JsonSerializer.Serialize(feature);
    }

    public static IReadOnlyList<Point2> FromGeoJsonPolygon(JsonElement geometry, CanonicalScale scale)
    {
        if (scale is null)
        {
            throw new ArgumentNullException(nameof(scale));
        }

        if (geometry.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Expected GeoJSON geometry object", nameof(geometry));
        }

        if (!geometry.TryGetProperty("type", out var typeElement) || typeElement.GetString() != "Polygon")
        {
            throw new ArgumentException("Expected GeoJSON Polygon geometry", nameof(geometry));
        }

        if (!geometry.TryGetProperty("coordinates", out var coordsElement) || coordsElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Geometry coordinates are missing or invalid", nameof(geometry));
        }

        if (coordsElement.GetArrayLength() == 0)
        {
            return Array.Empty<Point2>();
        }

        var ring = coordsElement[0];
        var vertices = new List<Point2>();

        foreach (var coord in ring.EnumerateArray())
        {
            if (coord.ValueKind != JsonValueKind.Array || coord.GetArrayLength() < 2)
            {
                continue;
            }

            var lon = coord[0].GetDouble();
            var lat = coord[1].GetDouble();
            var (x, y) = CanonicalSpatialConversions.LatLonToClu(lat, lon, scale);
            vertices.Add(new Point2(x, y));
        }

        if (vertices.Count > 3)
        {
            var first = vertices[0];
            var last = vertices[vertices.Count - 1];
            if (Math.Abs(first.X - last.X) < RegionPolygonValidator.Epsilon &&
                Math.Abs(first.Y - last.Y) < RegionPolygonValidator.Epsilon)
            {
                vertices.RemoveAt(vertices.Count - 1);
            }
        }

        if (!RegionPolygonValidator.IsCounterClockwise(vertices))
        {
            vertices.Reverse();
        }

        if (!RegionPolygonValidator.IsWithinExtent(vertices, scale.WorldExtent))
        {
            throw new ArgumentOutOfRangeException(nameof(geometry), "Polygon vertices are outside the world extent.");
        }

        return vertices;
    }
}
