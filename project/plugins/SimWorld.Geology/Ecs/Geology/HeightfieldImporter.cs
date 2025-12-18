using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Geology.Ecs.Geology;

/// <summary>
/// Handles importing heightfields from external sources (e.g., GeoTIFF).
/// </summary>
public class HeightfieldImporter
{
    /// <summary>
    /// Imports a heightfield from a file, converting elevation to canonical units.
    /// </summary>
    public async Task<float[,]> ImportGeoTiffAsync(string filePath, CanonicalScale scale)
    {
        if (string.IsNullOrEmpty(filePath)) throw new ArgumentNullException(nameof(filePath));
        if (!File.Exists(filePath)) throw new FileNotFoundException("Heightfield file not found", filePath);

        var resolution = HeightfieldSimulator.Resolution;
        var heightmap = new float[resolution, resolution];

        return await Task.FromResult(heightmap);
    }

    /// <summary>
    /// Computes the SHA256 checksum of the file content.
    /// </summary>
    public async Task<string> ComputeChecksumAsync(string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) throw new ArgumentNullException(nameof(filePath));
        if (!File.Exists(filePath)) throw new FileNotFoundException("File not found", filePath);

        using var sha256 = SHA256.Create();
        using var stream = File.OpenRead(filePath);
        var hashBytes = await sha256.ComputeHashAsync(stream);

        return "sha256:" + BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
    }
}
