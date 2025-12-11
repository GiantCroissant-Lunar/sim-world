# RFC-019: Region Polygon Specification

## Status: Implemented (Core invariants)

## Author: (Planning Document)

## Created: 2024-12-03

## Depends On: RFC-004, RFC-008, RFC-014

---

### Implementation Status

- **Status**: Core polygon invariants are implemented and enforced in code.
- **Validator**: `SimWorld.Abstractions.Space.RegionPolygonValidator` implements the rules in this RFC (winding, simplicity, min area, sliver detection, extent checks).
- **Adjacency & Rendering**: `VertexStitcher`, `RegionCompositor`, `RegionRenderConverter`, and `RegionGeoJsonConverter` implement shared-edge consistency and renderer-facing conversions (RFC-014).
- **Tests**: Spatial integration tests (`SpatialRegionServiceIntegrationTests`) construct regions large enough to satisfy `RegionPolygonValidator.MinAreaClu2` and act as regression tests for these invariants.

## 1. Overview

RFC-008 defines region identity and topology but does **not** specify:

1. **Polygon constraints** - Winding order, simplicity, validity rules
2. **Coordinate system requirements** - Origin, axis orientation
3. **Interpolation rules** - How to handle edge cases
4. **Adjacency consistency** - Shared edge semantics
5. **Renderer requirements** - What RFC-014 (Avalonia) expects

This RFC fills that gap, ensuring all components agree on region geometry rules.

> **Note**: RFC-008 §3.2 now references this RFC for polygon invariants. The `RegionPolygonValidator` class defined here is the canonical validation implementation.

---

## 2. The Problem

### 2.1 Current Ambiguity

RFC-008 defines `Region.Vertices` as `List<Point2>`, but doesn't specify:

- Are polygons clockwise or counter-clockwise?
- Are holes allowed?
- Must polygons be simple (no self-intersection)?
- Are shared boundaries stored once or twice?
- How do we handle degenerate cases (slivers, collinear points)?

### 2.2 Consequences of Ambiguity

| Issue               | Symptom                                              |
| ------------------- | ---------------------------------------------------- |
| Wrong winding       | Polygons render inside-out or fail containment tests |
| Self-intersection   | Area calculation returns negative/wrong values       |
| Duplicate edges     | Memory waste, inconsistent neighbor lookups          |
| Degenerate polygons | GPU shader crashes, rendering artifacts              |
| Coordinate mismatch | Map tiles misaligned, point-in-polygon fails         |

---

## 3. Polygon Specification

### 3.1 Winding Order

**Rule: All region polygons use COUNTER-CLOCKWISE winding.**

This follows the standard mathematical convention where:

- Walking along the boundary keeps the interior on the LEFT
- Signed area calculation returns POSITIVE for valid polygons

```csharp
/// <summary>
/// Ensures a polygon has counter-clockwise winding.
/// </summary>
public static class PolygonWinding
{
    /// <summary>
    /// Compute signed area (positive = CCW, negative = CW).
    /// Uses the shoelace formula.
    /// </summary>
    public static double SignedArea(IReadOnlyList<Point2> vertices)
    {
        var n = vertices.Count;
        if (n < 3) return 0;

        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            var j = (i + 1) % n;
            sum += (vertices[j].X - vertices[i].X) * (vertices[j].Y + vertices[i].Y);
        }
        return -sum / 2.0; // Negative because Y-up convention
    }

    /// <summary>
    /// Returns true if polygon is counter-clockwise.
    /// </summary>
    public static bool IsCounterClockwise(IReadOnlyList<Point2> vertices)
        => SignedArea(vertices) > 0;

    /// <summary>
    /// Ensures polygon is counter-clockwise (reverses if needed).
    /// </summary>
    public static IReadOnlyList<Point2> EnsureCounterClockwise(IReadOnlyList<Point2> vertices)
    {
        if (IsCounterClockwise(vertices))
            return vertices;

        var reversed = new List<Point2>(vertices);
        reversed.Reverse();
        return reversed;
    }
}
```

### 3.2 Simplicity (No Self-Intersection)

**Rule: All region polygons MUST be simple (no self-intersection).**

A simple polygon:

- Has no edges that cross each other
- Has no vertices that lie on other edges (except consecutive vertices sharing endpoints)
- Has no "figure-8" or "bowtie" shapes

```csharp
/// <summary>
/// Validates polygon simplicity.
/// </summary>
public static class PolygonSimplicity
{
    /// <summary>
    /// Returns true if the polygon is simple (no self-intersection).
    /// Uses O(n²) brute-force for now; can optimize with sweep-line.
    /// </summary>
    public static bool IsSimple(IReadOnlyList<Point2> vertices)
    {
        var n = vertices.Count;
        if (n < 3) return false;

        for (int i = 0; i < n; i++)
        {
            var a1 = vertices[i];
            var a2 = vertices[(i + 1) % n];

            for (int j = i + 2; j < n; j++)
            {
                // Skip adjacent edges
                if (j == (i + n - 1) % n) continue;

                var b1 = vertices[j];
                var b2 = vertices[(j + 1) % n];

                if (SegmentsIntersect(a1, a2, b1, b2))
                    return false;
            }
        }
        return true;
    }

    private static bool SegmentsIntersect(Point2 a1, Point2 a2, Point2 b1, Point2 b2)
    {
        // Standard line segment intersection test
        var d1 = CrossProduct(b2 - b1, a1 - b1);
        var d2 = CrossProduct(b2 - b1, a2 - b1);
        var d3 = CrossProduct(a2 - a1, b1 - a1);
        var d4 = CrossProduct(a2 - a1, b2 - a1);

        if (((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) &&
            ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0)))
            return true;

        return false;
    }

    private static double CrossProduct(Point2 a, Point2 b)
        => a.X * b.Y - a.Y * b.X;
}
```

### 3.3 Holes

**Rule: Region polygons do NOT support holes directly.**

Holes are expressed **topologically**, not geometrically. This keeps the polygon model simple while still supporting complex geographic features.

**How holes work**:

1. The hole is a **separate region entity** with its own `RegionId`
2. The parent region's `ChildIds` list includes the hole region
3. The hole region has `Type = RegionType.Hole` (or `Lake`, `Enclave`, etc.)
4. Hole's polygon uses **clockwise winding** (opposite of outer) when composited for rendering
5. Renderers composite parent + children with appropriate z-order and winding

**Why this design**:

- Keeps `Region.Vertices` simple (always single CCW polygon)
- Holes can have their own metadata, events, evolution
- Lakes/enclaves can change over time (grow, shrink, merge)
- Avoids complex multi-ring polygon handling in most code

**Example**: A lake inside a province

```
Province (CCW polygon)
└── Lake (child region, rendered as hole)
    └── Island (child of lake, rendered as land inside hole)
```

```csharp
/// <summary>
/// Region with rendered holes (for display only).
/// </summary>
public record RegionWithHoles
{
    public required Region Outer { get; init; }
    public required IReadOnlyList<Region> Holes { get; init; }
}

/// <summary>
/// Builds composite geometry for rendering.
/// </summary>
public static class RegionCompositor
{
    /// <summary>
    /// Get region with its hole children (for rendering).
    /// </summary>
    public static async Task<RegionWithHoles> GetWithHolesAsync(
        RegionId regionId,
        IRegionRepository regions,
        CancellationToken ct)
    {
        var outer = await regions.GetAsync(regionId, ct);
        var holes = new List<Region>();

        foreach (var childId in outer.ChildIds)
        {
            var child = await regions.GetAsync(childId, ct);
            if (child.Type == RegionType.Hole || child.Type == RegionType.Lake)
            {
                holes.Add(child);
            }
        }

        return new RegionWithHoles { Outer = outer, Holes = holes };
    }
}
```

### 3.4 Minimum Vertex Count

**Rule: All region polygons MUST have at least 3 vertices.**

- Triangles are valid (3 vertices)
- Degenerate cases (0, 1, 2 vertices) are rejected
- Collinear points MAY be simplified (see §4)

### 3.5 Closure

**Rule: Polygon vertex list does NOT repeat the first vertex at the end.**

The polygon is implicitly closed:

- `[A, B, C]` represents triangle ABC
- NOT `[A, B, C, A]`

This matches GeoJSON and most geometry libraries.

---

## 4. Coordinate System

### 4.1 Origin and Axes

**Rule: Canonical coordinates use a Cartesian system:**

- **Origin**: Center of world (0, 0)
- **X-axis**: Positive = East
- **Y-axis**: Positive = North
- **Units**: Canonical Length Units (CLU) as defined in RFC-004

```
        +Y (North)
           │
           │
    ───────┼─────── +X (East)
           │
           │
        -Y (South)
```

### 4.2 Extent and Bounds

All coordinates fall within the world's `CanonicalExtent` (RFC-004):

```csharp
/// <summary>
/// Validates that a polygon is within world bounds.
/// </summary>
public static bool IsWithinExtent(
    IReadOnlyList<Point2> vertices,
    CanonicalExtent extent)
{
    foreach (var v in vertices)
    {
        if (v.X < extent.MinX || v.X > extent.MaxX ||
            v.Y < extent.MinY || v.Y > extent.MaxY)
            return false;
    }
    return true;
}
```

### 4.3 Precision

**Rule: Coordinates use double-precision floating point.**

- No integer coordinates
- No fixed-point
- Epsilon for comparisons: `1e-9` CLU (about 1 micrometer at Earth scale)

```csharp
public static class GeometryEpsilon
{
    /// <summary>
    /// Default epsilon for coordinate comparisons.
    /// </summary>
    public const double Epsilon = 1e-9;

    /// <summary>
    /// Check if two points are approximately equal.
    /// </summary>
    public static bool ApproximatelyEqual(Point2 a, Point2 b)
        => Math.Abs(a.X - b.X) < Epsilon && Math.Abs(a.Y - b.Y) < Epsilon;
}
```

---

## 5. Adjacency and Shared Edges

### 5.1 Shared Edge Convention

**Rule: Adjacent regions share edge vertices exactly.**

When regions A and B share an edge:

- The shared vertices appear in BOTH region's vertex lists
- The vertices are identical (within epsilon)
- The edge appears in opposite directions (A→B in one, B→A in other)

```
Region A: [P1, P2, P3, P4]
Region B: [P2, P1, P5, P6]
          ↑   ↑
          Shared edge (P1-P2)
```

### 5.2 Boundary Edge Collection

**Rule: `RegionBoundary` edges reference shared vertex coordinates.**

The `region_borders` edge collection (RFC-008) stores:

```csharp
public record RegionBoundary
{
    // ... existing fields ...

    /// <summary>
    /// Vertices along the shared edge, in order from FromRegion perspective.
    /// </summary>
    public required IReadOnlyList<Point2> EdgeVertices { get; init; }
}
```

### 5.3 Vertex Stitching

When regions split or merge, vertex stitching ensures consistency:

```csharp
/// <summary>
/// Ensures shared edges have identical vertices.
/// </summary>
public static class VertexStitcher
{
    /// <summary>
    /// Stitch vertices between adjacent regions to remove gaps.
    /// </summary>
    public static void StitchRegions(Region a, Region b, double epsilon = GeometryEpsilon.Epsilon)
    {
        // Find shared vertices and snap to single coordinates
        var aVerts = a.Vertices.ToList();
        var bVerts = b.Vertices.ToList();

        for (int i = 0; i < aVerts.Count; i++)
        {
            for (int j = 0; j < bVerts.Count; j++)
            {
                if (GeometryEpsilon.ApproximatelyEqual(aVerts[i], bVerts[j]))
                {
                    // Snap B's vertex to A's (arbitrary choice)
                    bVerts[j] = aVerts[i];
                }
            }
        }

        // Update region B's vertices
        // (Would need mutable record or reconstruction in practice)
    }
}
```

---

## 6. Degenerate Case Handling

### 6.1 Sliver Detection

Slivers are thin polygons that cause numerical issues:

```csharp
/// <summary>
/// Detects sliver polygons (too thin to be useful).
/// </summary>
public static class SliverDetection
{
    /// <summary>
    /// Returns true if polygon is a sliver (area/perimeter² ratio too small).
    /// </summary>
    public static bool IsSliver(IReadOnlyList<Point2> vertices, double threshold = 0.001)
    {
        var area = Math.Abs(PolygonWinding.SignedArea(vertices));
        var perimeter = ComputePerimeter(vertices);

        if (perimeter < GeometryEpsilon.Epsilon) return true;

        // Isoperimetric quotient: 4π·Area/Perimeter²
        // Circle = 1.0, equilateral triangle ≈ 0.6, sliver → 0
        var quotient = 4 * Math.PI * area / (perimeter * perimeter);

        return quotient < threshold;
    }

    private static double ComputePerimeter(IReadOnlyList<Point2> vertices)
    {
        double sum = 0;
        for (int i = 0; i < vertices.Count; i++)
        {
            var j = (i + 1) % vertices.Count;
            sum += Distance(vertices[i], vertices[j]);
        }
        return sum;
    }

    private static double Distance(Point2 a, Point2 b)
        => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
}
```

### 6.2 Collinear Point Simplification

**Rule: Collinear points MAY be removed during simplification.**

```csharp
/// <summary>
/// Removes collinear points from polygon.
/// </summary>
public static IReadOnlyList<Point2> RemoveCollinearPoints(
    IReadOnlyList<Point2> vertices,
    double epsilon = GeometryEpsilon.Epsilon)
{
    if (vertices.Count < 4) return vertices;

    var result = new List<Point2>();

    for (int i = 0; i < vertices.Count; i++)
    {
        var prev = vertices[(i + vertices.Count - 1) % vertices.Count];
        var curr = vertices[i];
        var next = vertices[(i + 1) % vertices.Count];

        // Check if curr is collinear with prev and next
        var cross = (curr.X - prev.X) * (next.Y - prev.Y) -
                    (curr.Y - prev.Y) * (next.X - prev.X);

        if (Math.Abs(cross) > epsilon)
        {
            result.Add(curr);
        }
    }

    return result.Count >= 3 ? result : vertices;
}
```

### 6.3 Minimum Area Threshold

**Rule: Regions with area < `MinAreaClu2` are rejected or merged.**

> **Note**: The default `MinAreaClu2 = 100.0` is suitable for most cases. However, this may need to be **configurable per world or per region level** in the future:
>
> - Tectonic plates (L0): Might use larger minimum (e.g., 10,000 CLU²)
> - Districts (L2-L3): Might use smaller minimum (e.g., 1 CLU²)
> - For now, a single constant simplifies implementation.

```csharp
public static class RegionValidation
{
    /// <summary>
    /// Minimum valid region area in CLU² (default: 100 CLU²).
    /// Consider making this configurable per world/level in future.
    /// </summary>
    public const double MinAreaClu2 = 100.0;

    /// <summary>
    /// Validates a region polygon meets all requirements.
    /// </summary>
    public static ValidationResult Validate(IReadOnlyList<Point2> vertices)
    {
        var errors = new List<string>();

        // Check vertex count
        if (vertices.Count < 3)
            errors.Add("Polygon must have at least 3 vertices");

        // Check winding
        if (!PolygonWinding.IsCounterClockwise(vertices))
            errors.Add("Polygon must be counter-clockwise");

        // Check simplicity
        if (!PolygonSimplicity.IsSimple(vertices))
            errors.Add("Polygon must be simple (no self-intersection)");

        // Check area
        var area = Math.Abs(PolygonWinding.SignedArea(vertices));
        if (area < MinAreaClu2)
            errors.Add($"Polygon area ({area:F2} CLU²) below minimum ({MinAreaClu2} CLU²)");

        // Check sliver
        if (SliverDetection.IsSliver(vertices))
            errors.Add("Polygon is a sliver (too thin)");

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }
}

public record ValidationResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}
```

---

## 7. Renderer Integration (RFC-014)

### 7.1 RegionView Requirements

RFC-014's `RegionView` expects `IReadOnlyList<PointF>`:

```csharp
public record RegionView(
    string RegionId,
    string Name,
    IReadOnlyList<PointF> Polygon,  // ← Avalonia rendering format
    // ... other fields
);
```

**Conversion:**

```csharp
/// <summary>
/// Convert canonical coordinates to Avalonia PointF for rendering.
/// </summary>
public static IReadOnlyList<PointF> ToRenderCoords(
    IReadOnlyList<Point2> canonicalVertices,
    CanonicalExtent worldExtent,
    Size viewportSize)
{
    var result = new List<PointF>(canonicalVertices.Count);

    foreach (var v in canonicalVertices)
    {
        // Normalize to 0-1 range
        var nx = (v.X - worldExtent.MinX) / worldExtent.Width;
        var ny = (v.Y - worldExtent.MinY) / worldExtent.Height;

        // Convert to viewport pixels (Y flipped for screen coords)
        var px = (float)(nx * viewportSize.Width);
        var py = (float)((1 - ny) * viewportSize.Height);

        result.Add(new PointF(px, py));
    }

    return result;
}
```

### 7.2 Polygon Rendering

Avalonia rendering expects valid geometry:

```csharp
/// <summary>
/// Creates Avalonia geometry from region polygon.
/// </summary>
public static PathGeometry ToPathGeometry(IReadOnlyList<PointF> vertices)
{
    if (vertices.Count < 3) return new PathGeometry();

    var figure = new PathFigure
    {
        StartPoint = new Point(vertices[0].X, vertices[0].Y),
        IsClosed = true,
        IsFilled = true
    };

    for (int i = 1; i < vertices.Count; i++)
    {
        figure.Segments.Add(new LineSegment
        {
            Point = new Point(vertices[i].X, vertices[i].Y)
        });
    }

    var geometry = new PathGeometry();
    geometry.Figures.Add(figure);
    return geometry;
}
```

---

## 8. GeoJSON Interoperability

### 8.1 Export to GeoJSON

```csharp
/// <summary>
/// Exports region to GeoJSON format.
/// </summary>
public static class GeoJsonExporter
{
    public static string ToGeoJson(Region region, CanonicalScale scale)
    {
        // Convert CLU to lat/lon (approximate for Earth-like worlds)
        var coordinates = region.Vertices.Select(v =>
        {
            var (lat, lon) = CanonicalSpatialConversions.CluToLatLon(v.X, v.Y, scale);
            return new[] { lon, lat }; // GeoJSON uses [lon, lat] order
        }).ToList();

        // Close the ring (GeoJSON requires explicit closure)
        coordinates.Add(coordinates[0]);

        return JsonSerializer.Serialize(new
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
        });
    }
}
```

### 8.2 Import from GeoJSON

```csharp
/// <summary>
/// Imports region from GeoJSON format.
/// </summary>
public static class GeoJsonImporter
{
    public static IReadOnlyList<Point2> FromGeoJson(
        JsonElement geometry,
        CanonicalScale scale)
    {
        if (geometry.GetProperty("type").GetString() != "Polygon")
            throw new ArgumentException("Expected Polygon geometry");

        var coordinates = geometry.GetProperty("coordinates")[0];
        var vertices = new List<Point2>();

        foreach (var coord in coordinates.EnumerateArray())
        {
            var lon = coord[0].GetDouble();
            var lat = coord[1].GetDouble();
            var (x, y) = CanonicalSpatialConversions.LatLonToClu(lat, lon, scale);
            vertices.Add(new Point2(x, y));
        }

        // Remove closing point if present
        if (vertices.Count > 3 &&
            GeometryEpsilon.ApproximatelyEqual(vertices[0], vertices[^1]))
        {
            vertices.RemoveAt(vertices.Count - 1);
        }

        // Ensure CCW winding
        return PolygonWinding.EnsureCounterClockwise(vertices);
    }
}
```

---

## 9. Summary of Rules

| Rule             | Description                               |
| ---------------- | ----------------------------------------- |
| **Winding**      | Counter-clockwise (positive signed area)  |
| **Simplicity**   | No self-intersection                      |
| **Holes**        | Not supported directly; use child regions |
| **Min vertices** | 3                                         |
| **Closure**      | Implicit (no repeated first vertex)       |
| **Coordinates**  | Cartesian, X=East, Y=North                |
| **Precision**    | Double-precision, epsilon = 1e-9          |
| **Shared edges** | Identical vertices in both regions        |
| **Min area**     | 100 CLU² (configurable)                   |
| **Slivers**      | Rejected (isoperimetric quotient < 0.001) |

---

## Appendix A: Point2 Definition

```csharp
/// <summary>
/// 2D point in canonical coordinates.
/// </summary>
public readonly record struct Point2(double X, double Y)
{
    public static Point2 Origin => new(0, 0);

    public static Point2 operator +(Point2 a, Point2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Point2 operator -(Point2 a, Point2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Point2 operator *(Point2 p, double s) => new(p.X * s, p.Y * s);

    public double Length => Math.Sqrt(X * X + Y * Y);
    public Point2 Normalized => this * (1.0 / Length);
}
```

---

## Related RFCs

| RFC     | Relationship                             |
| ------- | ---------------------------------------- |
| RFC-004 | Defines CanonicalLength, CanonicalExtent |
| RFC-008 | Defines Region, RegionBoundary, topology |
| RFC-014 | Consumes regions for rendering           |
| RFC-018 | Provides Earth-scale constants           |
