using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using SimWorld.Infrastructure.Materialization.Snapshots;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

public sealed class SnapshotCompressorTests
{
    [Fact]
    public async Task CompressAndDecompress_RoundTripsData()
    {
        var compressor = new SnapshotCompressor();

        var originalText = new string('A', 1024) + new string('B', 1024) + new string('C', 1024);
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(originalText));

        var compressed = await compressor.CompressAsync(input);

        await using var decompressed = new MemoryStream();
        await compressor.DecompressAsync(compressed, decompressed);

        var roundTripped = Encoding.UTF8.GetString(decompressed.ToArray());
        Assert.Equal(originalText, roundTripped);
    }

    [Fact]
    public async Task CompressWithMetrics_ReportsReasonableCompressionRatio_ForRepetitiveData()
    {
        var compressor = new SnapshotCompressor(CompressionLevel.Optimal);

        // Highly repetitive payload to ensure good compression.
        var builder = new StringBuilder();
        for (var i = 0; i < 10_000; i++)
        {
            builder.Append("SNAPSHOT_SNAPSHOT_SNAPSHOT_");
        }

        var originalText = builder.ToString();
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(originalText));

        var (compressed, ratio) = await compressor.CompressWithMetricsAsync(input);

        Assert.True(ratio > 5.0, $"Expected compression ratio > 5.0, but was {ratio} (compressed length {compressed.Length}).");
    }
}
