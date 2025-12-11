using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using SimWorld.Host.Abstractions.Models;

namespace SimWorld.Window.Avalonia.Services;

/// <summary>
/// Builds Avalonia geometry from region polygons for rendering.
/// See RFC-019 §7.2 for specification.
/// </summary>
public static class RegionGeometryBuilder
{
    /// <summary>
    /// Creates Avalonia PathGeometry from render coordinates.
    /// </summary>
    /// <param name="vertices">Polygon vertices in render coordinates.</param>
    /// <returns>PathGeometry suitable for Avalonia rendering.</returns>
    public static PathGeometry ToPathGeometry(IReadOnlyList<PointF> vertices)
    {
        var geometry = new PathGeometry();

        if (vertices is null || vertices.Count < 3)
            return geometry;

        var figure = new PathFigure
        {
            StartPoint = new Point(vertices[0].X, vertices[0].Y),
            IsClosed = true,
            IsFilled = true
        };

        for (int i = 1; i < vertices.Count; i++)
        {
            figure.Segments!.Add(new LineSegment
            {
                Point = new Point(vertices[i].X, vertices[i].Y)
            });
        }

        geometry.Figures!.Add(figure);
        return geometry;
    }

    /// <summary>
    /// Creates Avalonia PathGeometry from render coordinate tuples.
    /// </summary>
    /// <param name="vertices">Polygon vertices as (X, Y) tuples.</param>
    /// <returns>PathGeometry suitable for Avalonia rendering.</returns>
    public static PathGeometry ToPathGeometry(IReadOnlyList<(float X, float Y)> vertices)
    {
        var geometry = new PathGeometry();

        if (vertices is null || vertices.Count < 3)
            return geometry;

        var figure = new PathFigure
        {
            StartPoint = new Point(vertices[0].X, vertices[0].Y),
            IsClosed = true,
            IsFilled = true
        };

        for (int i = 1; i < vertices.Count; i++)
        {
            figure.Segments!.Add(new LineSegment
            {
                Point = new Point(vertices[i].X, vertices[i].Y)
            });
        }

        geometry.Figures!.Add(figure);
        return geometry;
    }

    /// <summary>
    /// Creates a combined PathGeometry for a region with holes.
    /// Outer polygon uses CCW winding, holes use CW winding.
    /// </summary>
    /// <param name="outer">Outer polygon vertices.</param>
    /// <param name="holes">List of hole polygon vertices.</param>
    /// <returns>Combined PathGeometry with holes subtracted.</returns>
    public static PathGeometry ToPathGeometryWithHoles(
        IReadOnlyList<PointF> outer,
        IReadOnlyList<IReadOnlyList<PointF>> holes)
    {
        var geometry = new PathGeometry { FillRule = FillRule.EvenOdd };

        if (outer is null || outer.Count < 3)
            return geometry;

        // Add outer polygon (CCW)
        var outerFigure = new PathFigure
        {
            StartPoint = new Point(outer[0].X, outer[0].Y),
            IsClosed = true,
            IsFilled = true
        };

        for (int i = 1; i < outer.Count; i++)
        {
            outerFigure.Segments!.Add(new LineSegment
            {
                Point = new Point(outer[i].X, outer[i].Y)
            });
        }

        geometry.Figures!.Add(outerFigure);

        // Add hole polygons (CW - reversed from outer)
        if (holes is not null)
        {
            foreach (var hole in holes)
            {
                if (hole is null || hole.Count < 3) continue;

                var holeFigure = new PathFigure
                {
                    StartPoint = new Point(hole[0].X, hole[0].Y),
                    IsClosed = true,
                    IsFilled = true
                };

                for (int i = 1; i < hole.Count; i++)
                {
                    holeFigure.Segments!.Add(new LineSegment
                    {
                        Point = new Point(hole[i].X, hole[i].Y)
                    });
                }

                geometry.Figures.Add(holeFigure);
            }
        }

        return geometry;
    }

    /// <summary>
    /// Creates a PolylineGeometry (unfilled) from vertices for outlines.
    /// </summary>
    /// <param name="vertices">Polygon vertices.</param>
    /// <param name="closed">Whether to close the polyline.</param>
    /// <returns>PolylineGeometry for stroke rendering.</returns>
    public static PolylineGeometry ToPolylineGeometry(IReadOnlyList<PointF> vertices, bool closed = true)
    {
        var points = new Points();

        if (vertices is not null)
        {
            foreach (var v in vertices)
            {
                points.Add(new Point(v.X, v.Y));
            }
        }

        return new PolylineGeometry(points, closed);
    }
}
