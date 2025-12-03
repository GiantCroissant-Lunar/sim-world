using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Space;

namespace SimWorld.Abstractions.Geology;

/// <summary>
/// Service for managing terrain heightfields.
/// </summary>
public interface IHeightfieldService
{
    /// <summary>
    /// Create an empty heightfield with specified resolution.
    /// </summary>
    Task<Heightfield> CreateEmpty(CanonicalExtent extent, int resolution, CancellationToken ct = default);

    /// <summary>
    /// Fill a region with base height values.
    /// </summary>
    Task FillRegion(Heightfield heightfield, Region region, double baseHeight, CancellationToken ct = default);

    /// <summary>
    /// Apply Perlin noise to heightfield for terrain variation.
    /// </summary>
    Task ApplyPerlinNoise(Heightfield heightfield, int octaves, double persistence, double scale, long seed, CancellationToken ct = default);

    /// <summary>
    /// Compute checksum for heightfield verification.
    /// </summary>
    string ComputeChecksum(Heightfield heightfield);

    /// <summary>
    /// Check if heightfield exists for a world.
    /// </summary>
    Task<bool> ExistsAsync(string worldId, CancellationToken ct = default);
}

/// <summary>
/// Terrain heightfield representation.
/// </summary>
public record Heightfield
{
    public required string WorldId { get; init; }
    public required int Resolution { get; init; }
    public required double[,] Heights { get; init; }
    public required string Checksum { get; init; }
    public required CanonicalExtent Extent { get; init; }
}
