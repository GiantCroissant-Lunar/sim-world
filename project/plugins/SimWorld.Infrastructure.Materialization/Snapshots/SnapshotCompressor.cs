using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Infrastructure.Materialization.Snapshots;

/// <summary>
/// Provides Brotli-based compression utilities for snapshot payloads.
/// </summary>
public sealed class SnapshotCompressor
{
    /// <summary>
    /// Gets the compression level used when creating Brotli streams.
    /// </summary>
    public CompressionLevel CompressionLevel { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotCompressor"/> class.
    /// </summary>
    /// <param name="compressionLevel">Compression level to use for Brotli streams.</param>
    public SnapshotCompressor(CompressionLevel compressionLevel = CompressionLevel.Optimal)
    {
        CompressionLevel = compressionLevel;
    }

    /// <summary>
    /// Compresses the contents of the specified input stream into a new
    /// memory-backed stream using Brotli.
    /// </summary>
    /// <param name="input">Uncompressed input stream. The current position is used as the start.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A stream containing the compressed data positioned at the beginning.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="input"/> is <c>null</c>.</exception>
    public async Task<Stream> CompressAsync(Stream input, CancellationToken cancellationToken = default)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));

        cancellationToken.ThrowIfCancellationRequested();

        var output = new MemoryStream();

        await using (var brotli = new BrotliStream(output, CompressionLevel, leaveOpen: true))
        {
            await input.CopyToAsync(brotli, 81920, cancellationToken).ConfigureAwait(false);
        }

        output.Position = 0;
        return output;
    }

    /// <summary>
    /// Compresses the contents of the specified input stream and returns
    /// both the compressed stream and the compression ratio.
    /// </summary>
    /// <param name="input">Uncompressed input stream. The current position is used as the start.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// A tuple containing the compressed stream (positioned at the beginning)
    /// and the compression ratio <c>originalBytes / compressedBytes</c>. If the
    /// original size is unknown, the ratio is reported as <c>double.NaN</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="input"/> is <c>null</c>.</exception>
    public async Task<(Stream CompressedStream, double CompressionRatio)> CompressWithMetricsAsync(
        Stream input,
        CancellationToken cancellationToken = default)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));

        long originalLength = 0;
        if (input.CanSeek)
        {
            originalLength = input.Length - input.Position;
        }

        var compressed = await CompressAsync(input, cancellationToken).ConfigureAwait(false);

        double ratio;
        if (originalLength > 0 && compressed.Length > 0)
        {
            ratio = (double)originalLength / compressed.Length;
        }
        else
        {
            ratio = double.NaN;
        }

        return (compressed, ratio);
    }

    /// <summary>
    /// Decompresses Brotli-compressed data into the specified output stream.
    /// </summary>
    /// <param name="compressed">Compressed input stream. The current position is used as the start.</param>
    /// <param name="output">Destination stream for the decompressed data.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="compressed"/> or <paramref name="output"/> is <c>null</c>.
    /// </exception>
    public async Task DecompressAsync(
        Stream compressed,
        Stream output,
        CancellationToken cancellationToken = default)
    {
        if (compressed is null) throw new ArgumentNullException(nameof(compressed));
        if (output is null) throw new ArgumentNullException(nameof(output));

        cancellationToken.ThrowIfCancellationRequested();

        await using var brotli = new BrotliStream(compressed, CompressionMode.Decompress, leaveOpen: true);
        await brotli.CopyToAsync(output, 81920, cancellationToken).ConfigureAwait(false);

        if (output.CanSeek)
        {
            output.Position = 0;
        }
    }
}
