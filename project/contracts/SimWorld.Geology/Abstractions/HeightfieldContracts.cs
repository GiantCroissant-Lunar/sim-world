using System;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Service responsible for creating and manipulating terrain heightfields
/// during world creation and geological simulation.
/// </summary>
public interface IHeightfieldService
{
    /// <summary>
    /// Create an empty heightfield for the given world extent and resolution.
    /// </summary>
    Task<Heightfield> CreateEmpty(CanonicalExtent extent, int resolution, CancellationToken ct = default);

    /// <summary>
    /// Fill all cells whose centers fall inside the given region polygon with a base height.
    /// </summary>
    Task FillRegion(Heightfield heightfield, Region region, double baseHeight, CancellationToken ct = default);

    /// <summary>
    /// Apply fractal noise (Perlin-style) to the heightfield in-place.
    /// </summary>
    Task ApplyPerlinNoise(Heightfield heightfield, int octaves, double persistence, double scale, long seed, CancellationToken ct = default);

    /// <summary>
    /// Compute a stable checksum for the heightfield contents.
    /// </summary>
    string ComputeChecksum(Heightfield heightfield);

    /// <summary>
    /// Returns true if any heightfield has been created for the specified world.
    /// </summary>
    Task<bool> ExistsAsync(string worldId, CancellationToken ct = default);
}

/// <summary>
/// In-memory heightfield representation used by the world-creation pipeline.
/// </summary>
public sealed record Heightfield
{
    /// <summary>World identifier this heightfield belongs to.</summary>
    public string WorldId { get; init; } = string.Empty;

    /// <summary>Resolution of the square heightfield grid (Resolution x Resolution).</summary>
    public int Resolution { get; init; }
        = 256;

    /// <summary>Height samples in canonical length units (CLU).</summary>
    public double[,] Heights { get; init; } = new double[1, 1];

    /// <summary>Checksum of the height data (e.g., sha256:...</summary>
    public string Checksum { get; init; } = string.Empty;

    /// <summary>Canonical spatial extent the heightfield covers.</summary>
    /// <remarks>
    /// Defaults to a unit square (0,0)-(1,1); callers should override with the
    /// appropriate world extent when creating real heightfields.
    /// </remarks>
    public CanonicalExtent Extent { get; init; } = new CanonicalExtent(0, 0, 1, 1);
}
