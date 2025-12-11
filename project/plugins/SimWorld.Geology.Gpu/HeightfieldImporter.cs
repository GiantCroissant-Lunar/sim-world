using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using SimWorld.Geology.Abstractions;
using SimWorld.WebGpu;

namespace SimWorld.Geology.Gpu;

/// <summary>
/// Imports external heightfield data (DEMs, paleoDEMs) into GPU buffers (RFC-015 §7.2).
/// Handles coordinate transformation, resampling, and checksum verification.
/// </summary>
public class HeightfieldImporter
{
    private readonly IBufferManager _bufferManager;
    private readonly ILogger<HeightfieldImporter> _logger;

    public HeightfieldImporter(IBufferManager bufferManager, ILogger<HeightfieldImporter> logger)
    {
        _bufferManager = bufferManager;
        _logger = logger;
    }

    /// <summary>
    /// Import raw heightfield data into a GPU buffer.
    /// </summary>
    /// <param name="heightData">Elevation data in meters, row-major order.</param>
    /// <param name="width">Grid width in cells.</param>
    /// <param name="height">Grid height in cells.</param>
    /// <param name="bufferName">Optional name for the buffer.</param>
    /// <returns>Buffer ID and checksum.</returns>
    public async Task<(int BufferId, string Checksum)> ImportAsync(
        float[] heightData,
        int width,
        int height,
        string? bufferName = null,
        CancellationToken ct = default)
    {
        if (heightData.Length != width * height)
            throw new ArgumentException($"Data length {heightData.Length} doesn't match dimensions {width}x{height}");

        // Compute checksum for integrity verification (RFC-015 §3.2)
        var checksum = ComputeChecksum(heightData);

        // Allocate GPU buffer
        var sizeBytes = width * height * sizeof(float);
        int bufferId;

        if (!string.IsNullOrEmpty(bufferName))
        {
            bufferId = _bufferManager.GetOrAllocate(bufferName, sizeBytes, BufferUsage.Storage | BufferUsage.CopyDst);
        }
        else
        {
            bufferId = _bufferManager.AllocateBuffer(sizeBytes, BufferUsage.Storage | BufferUsage.CopyDst);
        }

        // Upload data to GPU
        await _bufferManager.UploadAsync(bufferId, heightData.AsMemory(), ct);

        _logger.LogInformation(
            "Imported heightfield {Width}x{Height} into buffer {BufferId}, checksum={Checksum}",
            width, height, bufferId, checksum[..16] + "...");

        return (bufferId, checksum);
    }

    /// <summary>
    /// Import heightfield for a terrain keyframe.
    /// </summary>
    public async Task<int> ImportKeyframeAsync(
        TerrainKeyframe keyframe,
        float[] heightData,
        int width,
        int height,
        CancellationToken ct = default)
    {
        var bufferName = $"keyframe_{keyframe.Id}";
        var (bufferId, computedChecksum) = await ImportAsync(heightData, width, height, bufferName, ct);

        // Verify checksum matches keyframe (if provided)
        if (!string.IsNullOrEmpty(keyframe.HeightfieldChecksum) &&
            keyframe.HeightfieldChecksum != computedChecksum)
        {
            _logger.LogWarning(
                "Checksum mismatch for keyframe {Id}: expected {Expected}, got {Actual}",
                keyframe.Id, keyframe.HeightfieldChecksum, computedChecksum);
        }

        return bufferId;
    }

    /// <summary>
    /// Resample heightfield to target dimensions using bilinear interpolation.
    /// </summary>
    public static float[] Resample(
        float[] sourceData,
        int sourceWidth,
        int sourceHeight,
        int targetWidth,
        int targetHeight)
    {
        var result = new float[targetWidth * targetHeight];

        var scaleX = (float)(sourceWidth - 1) / (targetWidth - 1);
        var scaleY = (float)(sourceHeight - 1) / (targetHeight - 1);

        for (int ty = 0; ty < targetHeight; ty++)
        {
            for (int tx = 0; tx < targetWidth; tx++)
            {
                var sx = tx * scaleX;
                var sy = ty * scaleY;

                var x0 = (int)sx;
                var y0 = (int)sy;
                var x1 = Math.Min(x0 + 1, sourceWidth - 1);
                var y1 = Math.Min(y0 + 1, sourceHeight - 1);

                var fx = sx - x0;
                var fy = sy - y0;

                // Bilinear interpolation
                var h00 = sourceData[y0 * sourceWidth + x0];
                var h10 = sourceData[y0 * sourceWidth + x1];
                var h01 = sourceData[y1 * sourceWidth + x0];
                var h11 = sourceData[y1 * sourceWidth + x1];

                var h0 = h00 + fx * (h10 - h00);
                var h1 = h01 + fx * (h11 - h01);
                var h = h0 + fy * (h1 - h0);

                result[ty * targetWidth + tx] = h;
            }
        }

        return result;
    }

    /// <summary>
    /// Compute SHA256 checksum for heightfield data.
    /// </summary>
    public static string ComputeChecksum(float[] heightData)
    {
        var bytes = new byte[heightData.Length * sizeof(float)];
        Buffer.BlockCopy(heightData, 0, bytes, 0, bytes.Length);

        var hash = SHA256.HashData(bytes);
        return "sha256:" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Normalize elevation values to a standard range.
    /// </summary>
    /// <param name="data">Elevation data.</param>
    /// <param name="minMeters">Minimum elevation in meters (e.g., -10000 for ocean trenches).</param>
    /// <param name="maxMeters">Maximum elevation in meters (e.g., 10000 for mountains).</param>
    public static void ClampElevations(float[] data, float minMeters = -10000f, float maxMeters = 10000f)
    {
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = Math.Clamp(data[i], minMeters, maxMeters);
        }
    }

    /// <summary>
    /// Fill missing data (NaN or sentinel values) with interpolated values.
    /// </summary>
    public static void FillMissingData(float[] data, int width, int height, float sentinel = float.NaN)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var idx = y * width + x;
                if (float.IsNaN(data[idx]) || data[idx] == sentinel)
                {
                    data[idx] = InterpolateFromNeighbors(data, width, height, x, y, sentinel);
                }
            }
        }
    }

    private static float InterpolateFromNeighbors(float[] data, int width, int height, int x, int y, float sentinel)
    {
        float sum = 0;
        int count = 0;

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;

                var nx = x + dx;
                var ny = y + dy;

                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                {
                    var val = data[ny * width + nx];
                    if (!float.IsNaN(val) && val != sentinel)
                    {
                        sum += val;
                        count++;
                    }
                }
            }
        }

        return count > 0 ? sum / count : 0f;
    }
}
