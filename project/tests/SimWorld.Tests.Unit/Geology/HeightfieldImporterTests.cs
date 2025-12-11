using SimWorld.Geology.Gpu;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

/// <summary>
/// Unit tests for <see cref="HeightfieldImporter"/> (RFC-015).
/// </summary>
public class HeightfieldImporterTests
{
    [Fact]
    public void ComputeChecksum_ShouldReturnSha256Format()
    {
        var data = new float[] { 1.0f, 2.0f, 3.0f, 4.0f };

        var checksum = HeightfieldImporter.ComputeChecksum(data);

        Assert.StartsWith("sha256:", checksum);
        Assert.Equal(71, checksum.Length); // "sha256:" + 64 hex chars
    }

    [Fact]
    public void ComputeChecksum_ShouldBeDeterministic()
    {
        var data = new float[] { 1.0f, 2.0f, 3.0f, 4.0f };

        var checksum1 = HeightfieldImporter.ComputeChecksum(data);
        var checksum2 = HeightfieldImporter.ComputeChecksum(data);

        Assert.Equal(checksum1, checksum2);
    }

    [Fact]
    public void ComputeChecksum_ShouldDifferForDifferentData()
    {
        var data1 = new float[] { 1.0f, 2.0f, 3.0f, 4.0f };
        var data2 = new float[] { 1.0f, 2.0f, 3.0f, 5.0f };

        var checksum1 = HeightfieldImporter.ComputeChecksum(data1);
        var checksum2 = HeightfieldImporter.ComputeChecksum(data2);

        Assert.NotEqual(checksum1, checksum2);
    }

    [Fact]
    public void Resample_ShouldPreserveCorners()
    {
        // 2x2 source
        var source = new float[]
        {
            0f, 100f,
            200f, 300f
        };

        // Resample to 4x4
        var result = HeightfieldImporter.Resample(source, 2, 2, 4, 4);

        Assert.Equal(16, result.Length);
        Assert.Equal(0f, result[0], precision: 3);       // Top-left corner
        Assert.Equal(100f, result[3], precision: 3);     // Top-right corner
        Assert.Equal(200f, result[12], precision: 3);    // Bottom-left corner
        Assert.Equal(300f, result[15], precision: 3);    // Bottom-right corner
    }

    [Fact]
    public void Resample_ShouldInterpolateMidpoints()
    {
        // 2x2 source
        var source = new float[]
        {
            0f, 100f,
            0f, 100f
        };

        // Resample to 3x3
        var result = HeightfieldImporter.Resample(source, 2, 2, 3, 3);

        // Middle column should be interpolated
        Assert.Equal(50f, result[1], precision: 3);  // Top middle
        Assert.Equal(50f, result[4], precision: 3);  // Center
        Assert.Equal(50f, result[7], precision: 3);  // Bottom middle
    }

    [Fact]
    public void Resample_SameSize_ShouldReturnEquivalentData()
    {
        var source = new float[] { 1f, 2f, 3f, 4f };

        var result = HeightfieldImporter.Resample(source, 2, 2, 2, 2);

        Assert.Equal(4, result.Length);
        Assert.Equal(1f, result[0], precision: 3);
        Assert.Equal(2f, result[1], precision: 3);
        Assert.Equal(3f, result[2], precision: 3);
        Assert.Equal(4f, result[3], precision: 3);
    }

    [Fact]
    public void ClampElevations_ShouldClampValues()
    {
        var data = new float[] { -15000f, -5000f, 0f, 5000f, 15000f };

        HeightfieldImporter.ClampElevations(data, -10000f, 10000f);

        Assert.Equal(-10000f, data[0]);
        Assert.Equal(-5000f, data[1]);
        Assert.Equal(0f, data[2]);
        Assert.Equal(5000f, data[3]);
        Assert.Equal(10000f, data[4]);
    }

    [Fact]
    public void FillMissingData_ShouldInterpolateNaN()
    {
        var data = new float[]
        {
            100f, 100f, 100f,
            100f, float.NaN, 100f,
            100f, 100f, 100f
        };

        HeightfieldImporter.FillMissingData(data, 3, 3);

        Assert.Equal(100f, data[4], precision: 3); // Center was NaN, now interpolated
    }

    [Fact]
    public void FillMissingData_ShouldHandleCustomSentinel()
    {
        var data = new float[]
        {
            100f, 100f, 100f,
            100f, -9999f, 100f,
            100f, 100f, 100f
        };

        HeightfieldImporter.FillMissingData(data, 3, 3, sentinel: -9999f);

        Assert.Equal(100f, data[4], precision: 3);
    }

    [Fact]
    public void FillMissingData_EdgeCase_ShouldHandleAllValidData()
    {
        var data = new float[] { 1f, 2f, 3f, 4f };

        HeightfieldImporter.FillMissingData(data, 2, 2);

        // Should be unchanged
        Assert.Equal(1f, data[0]);
        Assert.Equal(2f, data[1]);
        Assert.Equal(3f, data[2]);
        Assert.Equal(4f, data[3]);
    }
}
