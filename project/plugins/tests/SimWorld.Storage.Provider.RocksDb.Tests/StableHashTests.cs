using SimWorld.Storage.Provider.RocksDb.Infrastructure;
using Xunit;

namespace SimWorld.Storage.Provider.RocksDb.Tests;

/// <summary>
/// Tests for <see cref="StableHash"/> deterministic hash functions.
/// Critical: These tests verify RFC-026 §9.4 requirement that persisted identifiers
/// must be deterministic across processes/machines.
/// </summary>
public class StableHashTests
{
    [Fact]
    public void Fnv1a32_EmptyInput_ReturnsOffsetBasis()
    {
        // FNV-1a offset basis for 32-bit
        const uint expectedOffsetBasis = 0x811c9dc5;

        var result = StableHash.Fnv1a32(ReadOnlySpan<byte>.Empty);

        Assert.Equal(expectedOffsetBasis, result);
    }

    [Fact]
    public void Fnv1a32_KnownInput_ReturnsKnownHash()
    {
        // Test vector from FNV specification
        var input = "hello"u8;

        var result = StableHash.Fnv1a32(input);

        // This is the expected FNV-1a hash for "hello"
        Assert.Equal(0x4f9f2cabu, result);
    }

    [Fact]
    public void Fnv1a32_String_IsConsistent()
    {
        const string input = "evolves_from";

        var result1 = StableHash.Fnv1a32(input);
        var result2 = StableHash.Fnv1a32(input);

        Assert.Equal(result1, result2);
    }

    [Fact]
    public void Fnv1a64_EmptyInput_ReturnsOffsetBasis()
    {
        // FNV-1a offset basis for 64-bit
        const ulong expectedOffsetBasis = 0xcbf29ce484222325;

        var result = StableHash.Fnv1a64(ReadOnlySpan<byte>.Empty);

        Assert.Equal(expectedOffsetBasis, result);
    }

    [Fact]
    public void Fnv1a64_KnownInput_ReturnsKnownHash()
    {
        var input = "hello"u8;

        var result = StableHash.Fnv1a64(input);

        // Expected FNV-1a 64-bit hash for "hello"
        Assert.Equal(0xa430d84680aabd0bUL, result);
    }

    [Fact]
    public void GetEdgeTypeId_ReturnsConsistentValues()
    {
        const string edgeCollection = "derived_from";

        var id1 = StableHash.GetEdgeTypeId(edgeCollection);
        var id2 = StableHash.GetEdgeTypeId(edgeCollection);

        Assert.Equal(id1, id2);
    }

    [Fact]
    public void GetEdgeTypeId_DifferentCollections_ReturnsDifferentIds()
    {
        var id1 = StableHash.GetEdgeTypeId("evolves_from");
        var id2 = StableHash.GetEdgeTypeId("derived_from");
        var id3 = StableHash.GetEdgeTypeId("borders");

        Assert.NotEqual(id1, id2);
        Assert.NotEqual(id2, id3);
        Assert.NotEqual(id1, id3);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(-1L)]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    public void WriteBigEndian_ReadBigEndian_RoundTrips(long value)
    {
        Span<byte> buffer = stackalloc byte[8];

        StableHash.WriteBigEndian(value, buffer);
        var result = StableHash.ReadBigEndian(buffer);

        Assert.Equal(value, result);
    }

    [Fact]
    public void WriteBigEndian_ProducesLexicographicOrder()
    {
        // For positive values, big-endian should maintain sort order
        Span<byte> buffer1 = stackalloc byte[8];
        Span<byte> buffer2 = stackalloc byte[8];

        StableHash.WriteBigEndian(100L, buffer1);
        StableHash.WriteBigEndian(200L, buffer2);

        // buffer2 should be lexicographically greater
        Assert.True(buffer1.SequenceCompareTo(buffer2) < 0);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(uint.MaxValue)]
    public void WriteBigEndian_Int_ReadBigEndian_RoundTrips(uint value)
    {
        Span<byte> buffer = stackalloc byte[4];
        var intValue = unchecked((int)value);

        StableHash.WriteBigEndian(intValue, buffer);
        var result = StableHash.ReadBigEndianInt32(buffer);

        Assert.Equal(intValue, result);
    }
}
