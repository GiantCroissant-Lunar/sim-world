using Microsoft.Extensions.Logging.Abstractions;
using SimWorld.WebGpu;
using SimWorld.WebGpu.Core;
using Xunit;

namespace SimWorld.Tests.Unit.WebGpu;

/// <summary>
/// Tests for the CPU fallback buffer manager (RFC-013).
/// </summary>
public sealed class CpuBufferManagerTests : IDisposable
{
    private readonly CpuBufferManager _bufferManager;

    public CpuBufferManagerTests()
    {
        _bufferManager = new CpuBufferManager(NullLogger<CpuBufferManager>.Instance);
    }

    public void Dispose()
    {
        _bufferManager.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void AllocateBuffer_ReturnsUniqueIds()
    {
        var id1 = _bufferManager.AllocateBuffer(1024, BufferUsage.Storage);
        var id2 = _bufferManager.AllocateBuffer(2048, BufferUsage.Storage);

        Assert.NotEqual(id1, id2);
        Assert.True(_bufferManager.BufferExists(id1));
        Assert.True(_bufferManager.BufferExists(id2));
    }

    [Fact]
    public void GetOrAllocate_ReturnsSameIdForSameName()
    {
        var id1 = _bufferManager.GetOrAllocate("test_buffer", 1024, BufferUsage.Storage);
        var id2 = _bufferManager.GetOrAllocate("test_buffer", 2048, BufferUsage.Storage);

        Assert.Equal(id1, id2);
        Assert.Equal(1024, _bufferManager.GetBufferSize(id1));
    }

    [Fact]
    public async Task UploadAsync_AndDownloadAsync_PreservesData()
    {
        var id = _bufferManager.AllocateBuffer(16, BufferUsage.Storage);
        var data = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };

        await _bufferManager.UploadAsync(id, data);
        var result = await _bufferManager.DownloadAsync(id);

        Assert.Equal(data, result.ToArray());
    }

    [Fact]
    public async Task UploadFloats_AndDownloadFloats_PreservesData()
    {
        var id = _bufferManager.AllocateBuffer(16, BufferUsage.Storage);
        var data = new float[] { 1.0f, 2.5f, 3.14159f, 42.0f };

        await _bufferManager.UploadAsync(id, data.AsMemory());
        var result = await _bufferManager.DownloadFloatsAsync(id);

        Assert.Equal(data.Length, result.Length);
        for (int i = 0; i < data.Length; i++)
        {
            Assert.Equal(data[i], result.Span[i], precision: 6);
        }
    }

    [Fact]
    public void GetFloatSpan_AllowsDirectAccess()
    {
        var id = _bufferManager.AllocateBuffer(16, BufferUsage.Storage);
        var span = _bufferManager.GetFloatSpan(id);

        span[0] = 1.0f;
        span[1] = 2.0f;
        span[2] = 3.0f;
        span[3] = 4.0f;

        var readSpan = _bufferManager.GetFloatSpan(id);
        Assert.Equal(1.0f, readSpan[0]);
        Assert.Equal(4.0f, readSpan[3]);
    }

    [Fact]
    public void ReleaseBuffer_RemovesBuffer()
    {
        var id = _bufferManager.AllocateBuffer(1024, BufferUsage.Storage);
        Assert.True(_bufferManager.BufferExists(id));

        _bufferManager.ReleaseBuffer(id);
        Assert.False(_bufferManager.BufferExists(id));
    }

    [Fact]
    public void ReleaseAll_RemovesAllBuffers()
    {
        var id1 = _bufferManager.AllocateBuffer(1024, BufferUsage.Storage);
        var id2 = _bufferManager.AllocateBuffer(2048, BufferUsage.Storage);

        _bufferManager.ReleaseAll();

        Assert.False(_bufferManager.BufferExists(id1));
        Assert.False(_bufferManager.BufferExists(id2));
    }

    [Fact]
    public void GetBufferSize_ReturnsCorrectSize()
    {
        var id = _bufferManager.AllocateBuffer(4096, BufferUsage.Storage);
        Assert.Equal(4096, _bufferManager.GetBufferSize(id));
    }

    [Fact]
    public void Dispose_ReleasesAllResources()
    {
        var manager = new CpuBufferManager(NullLogger<CpuBufferManager>.Instance);
        var id = manager.AllocateBuffer(1024, BufferUsage.Storage);

        manager.Dispose();

        Assert.Throws<ObjectDisposedException>(() => manager.AllocateBuffer(1024, BufferUsage.Storage));
    }
}
