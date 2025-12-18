using System;
using System.Collections.Generic;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Converts canonical coordinates to render coordinates for display.
/// See RFC-019 §7 for specification.
/// </summary>
public static class RegionRenderConverter
{
    /// <summary>
    /// Converts canonical coordinates to normalized viewport coordinates.
    /// Y-axis is flipped for screen coordinate systems (Y-down).
    /// </summary>
    /// <param name="canonicalVertices">Vertices in canonical length units (CLU).</param>
    /// <param name="worldExtent">The world's canonical extent.</param>
    /// <param name="viewportWidth">Viewport width in pixels.</param>
    /// <param name="viewportHeight">Viewport height in pixels.</param>
    /// <returns>Vertices in viewport pixel coordinates.</returns>
    public static IReadOnlyList<(float X, float Y)> ToRenderCoords(
        IReadOnlyList<Point2> canonicalVertices,
        CanonicalExtent worldExtent,
        double viewportWidth,
        double viewportHeight)
    {
        if (canonicalVertices is null) throw new ArgumentNullException(nameof(canonicalVertices));

        var result = new List<(float, float)>(canonicalVertices.Count);

        foreach (var v in canonicalVertices)
        {
            // Normalize to 0-1 range
            var nx = (v.X - worldExtent.MinX) / worldExtent.Width;
            var ny = (v.Y - worldExtent.MinY) / worldExtent.Height;

            // Convert to viewport pixels (Y flipped for screen coords)
            var px = (float)(nx * viewportWidth);
            var py = (float)((1 - ny) * viewportHeight);

            result.Add((px, py));
        }

        return result;
    }

    /// <summary>
    /// Converts canonical coordinates to normalized coordinates (0-1 range).
    /// </summary>
    /// <param name="canonicalVertices">Vertices in canonical length units (CLU).</param>
    /// <param name="worldExtent">The world's canonical extent.</param>
    /// <returns>Vertices in normalized coordinates (0-1 range).</returns>
    public static IReadOnlyList<(double X, double Y)> ToNormalizedCoords(
        IReadOnlyList<Point2> canonicalVertices,
        CanonicalExtent worldExtent)
    {
        if (canonicalVertices is null) throw new ArgumentNullException(nameof(canonicalVertices));

        var result = new List<(double, double)>(canonicalVertices.Count);

        foreach (var v in canonicalVertices)
        {
            var nx = (v.X - worldExtent.MinX) / worldExtent.Width;
            var ny = (v.Y - worldExtent.MinY) / worldExtent.Height;
            result.Add((nx, ny));
        }

        return result;
    }

    /// <summary>
    /// Converts render coordinates back to canonical coordinates.
    /// </summary>
    /// <param name="renderX">X coordinate in viewport pixels.</param>
    /// <param name="renderY">Y coordinate in viewport pixels.</param>
    /// <param name="worldExtent">The world's canonical extent.</param>
    /// <param name="viewportWidth">Viewport width in pixels.</param>
    /// <param name="viewportHeight">Viewport height in pixels.</param>
    /// <returns>Point in canonical coordinates.</returns>
    public static Point2 FromRenderCoords(
        float renderX,
        float renderY,
        CanonicalExtent worldExtent,
        double viewportWidth,
        double viewportHeight)
    {
        // Convert from viewport to normalized (0-1)
        var nx = renderX / viewportWidth;
        var ny = 1 - (renderY / viewportHeight); // Y-flip

        // Convert to canonical
        var x = worldExtent.MinX + nx * worldExtent.Width;
        var y = worldExtent.MinY + ny * worldExtent.Height;

        return new Point2(x, y);
    }

    /// <summary>
    /// Computes the bounding box of vertices in render coordinates.
    /// </summary>
    /// <param name="renderVertices">Vertices in render coordinates.</param>
    /// <returns>Bounding box as (minX, minY, maxX, maxY).</returns>
    public static (float MinX, float MinY, float MaxX, float MaxY) ComputeRenderBounds(
        IReadOnlyList<(float X, float Y)> renderVertices)
    {
        if (renderVertices is null || renderVertices.Count == 0)
            return (0, 0, 0, 0);

        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;

        foreach (var (x, y) in renderVertices)
        {
            if (x < minX) minX = x;
            if (y < minY) minY = y;
            if (x > maxX) maxX = x;
            if (y > maxY) maxY = y;
        }

        return (minX, minY, maxX, maxY);
    }

    /// <summary>
    /// Computes the centroid of vertices in render coordinates.
    /// </summary>
    /// <param name="renderVertices">Vertices in render coordinates.</param>
    /// <returns>Centroid point.</returns>
    public static (float X, float Y) ComputeRenderCentroid(
        IReadOnlyList<(float X, float Y)> renderVertices)
    {
        if (renderVertices is null || renderVertices.Count == 0)
            return (0, 0);

        float sumX = 0, sumY = 0;
        foreach (var (x, y) in renderVertices)
        {
            sumX += x;
            sumY += y;
        }

        return (sumX / renderVertices.Count, sumY / renderVertices.Count);
    }
}
