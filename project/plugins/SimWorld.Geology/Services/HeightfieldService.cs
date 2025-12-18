using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Geology.Services;

/// <summary>
/// In-memory implementation of <see cref="IHeightfieldService"/> used by the world-creation pipeline.
/// </summary>
public sealed class HeightfieldService : IHeightfieldService
{
    private volatile bool _hasAnyHeightfield;

    /// <inheritdoc />
    public Task<Heightfield> CreateEmpty(CanonicalExtent extent, int resolution, CancellationToken ct = default)
    {
        if (resolution <= 0) throw new ArgumentOutOfRangeException(nameof(resolution));

        var heights = new double[resolution, resolution];

        var heightfield = new Heightfield
        {
            WorldId = string.Empty,
            Resolution = resolution,
            Heights = heights,
            Checksum = string.Empty,
            Extent = extent
        };

        _hasAnyHeightfield = true;

        return Task.FromResult(heightfield);
    }

    /// <inheritdoc />
    public Task FillRegion(Heightfield heightfield, Region region, double baseHeight, CancellationToken ct = default)
    {
        if (heightfield is null) throw new ArgumentNullException(nameof(heightfield));
        if (region is null) throw new ArgumentNullException(nameof(region));

        var vertices = region.Vertices;
        if (vertices is null || vertices.Count < 3)
        {
            return Task.CompletedTask;
        }

        var resolution = heightfield.Resolution;
        var extent = heightfield.Extent;

        var stepX = extent.Width / resolution;
        var stepY = extent.Height / resolution;

        for (var y = 0; y < resolution; y++)
        {
            ct.ThrowIfCancellationRequested();
            var cy = extent.MinY + (y + 0.5) * stepY;

            for (var x = 0; x < resolution; x++)
            {
                var cx = extent.MinX + (x + 0.5) * stepX;

                if (PointInPolygon(vertices, cx, cy))
                {
                    heightfield.Heights[x, y] = baseHeight;
                }
            }
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ApplyPerlinNoise(Heightfield heightfield, int octaves, double persistence, double scale, long seed, CancellationToken ct = default)
    {
        if (heightfield is null) throw new ArgumentNullException(nameof(heightfield));
        if (octaves <= 0) throw new ArgumentOutOfRangeException(nameof(octaves));
        if (scale <= 0) throw new ArgumentOutOfRangeException(nameof(scale));

        var resolution = heightfield.Resolution;
        var extent = heightfield.Extent;

        var intSeed = unchecked((int)seed);

        for (var y = 0; y < resolution; y++)
        {
            ct.ThrowIfCancellationRequested();
            var ny = extent.MinY + (double)y / resolution * extent.Height;

            for (var x = 0; x < resolution; x++)
            {
                var nx = extent.MinX + (double)x / resolution * extent.Width;
                var value = FractalNoise(nx / scale, ny / scale, octaves, persistence, intSeed);
                heightfield.Heights[x, y] += value;
            }
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public string ComputeChecksum(Heightfield heightfield)
    {
        if (heightfield is null) throw new ArgumentNullException(nameof(heightfield));

        var resolution = heightfield.Resolution;
        var buffer = new byte[resolution * resolution * sizeof(double)];
        var offset = 0;

        for (var y = 0; y < resolution; y++)
        {
            for (var x = 0; x < resolution; x++)
            {
                var bytes = BitConverter.GetBytes(heightfield.Heights[x, y]);
                Buffer.BlockCopy(bytes, 0, buffer, offset, bytes.Length);
                offset += bytes.Length;
            }
        }

        var hash = SHA256.HashData(buffer);
        return "sha256:" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string worldId, CancellationToken ct = default)
    {
        return Task.FromResult(_hasAnyHeightfield);
    }

    private static bool PointInPolygon(IReadOnlyList<Point2> polygon, double x, double y)
    {
        var inside = false;
        var count = polygon.Count;
        if (count < 3)
        {
            return false;
        }

        var j = count - 1;
        for (var i = 0; i < count; i++)
        {
            var pi = polygon[i];
            var pj = polygon[j];

            var intersects = ((pi.Y > y) != (pj.Y > y)) &&
                             (x < (pj.X - pi.X) * (y - pi.Y) / ((pj.Y - pi.Y) + double.Epsilon) + pi.X);

            if (intersects)
            {
                inside = !inside;
            }

            j = i;
        }

        return inside;
    }

    private static double FractalNoise(double x, double y, int octaves, double persistence, int seed)
    {
        var total = 0.0;
        var frequency = 1.0;
        var amplitude = 1.0;
        var maxValue = 0.0;

        for (var i = 0; i < octaves; i++)
        {
            total += ValueNoise(x * frequency, y * frequency, seed + i) * amplitude;
            maxValue += amplitude;
            amplitude *= persistence;
            frequency *= 2.0;
        }

        return maxValue > 0 ? total / maxValue : 0.0;
    }

    private static double ValueNoise(double x, double y, int seed)
    {
        var xi = (int)Math.Floor(x);
        var yi = (int)Math.Floor(y);

        return SmoothedNoise(xi, yi, seed);
    }

    private static double SmoothedNoise(int x, int y, int seed)
    {
        var corners = (RawNoise(x - 1, y - 1, seed) + RawNoise(x + 1, y - 1, seed) + RawNoise(x - 1, y + 1, seed) + RawNoise(x + 1, y + 1, seed)) / 16.0;
        var sides = (RawNoise(x - 1, y, seed) + RawNoise(x + 1, y, seed) + RawNoise(x, y - 1, seed) + RawNoise(x, y + 1, seed)) / 8.0;
        var center = RawNoise(x, y, seed) / 4.0;
        return corners + sides + center;
    }

    private static double RawNoise(int x, int y, int seed)
    {
        unchecked
        {
            var n = x * 73856093 ^ y * 19349663 ^ seed * 83492791;
            n = (n << 13) ^ n;
            var nn = n * (n * n * 15731 + 789221) + 1376312589;
            return 1.0 - ((nn & 0x7fffffff) / 1073741824.0);
        }
    }
}
