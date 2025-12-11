using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using SimWorld.WebGpu;

namespace SimWorld.WebGpu.Core;

/// <summary>
/// CPU-based buffer manager for fallback when GPU is not available (RFC-013 §10.2).
/// Provides the same interface as GPU buffer manager but stores data in managed memory.
/// </summary>
public sealed class CpuBufferManager : IBufferManager
{
    private readonly ILogger<CpuBufferManager> _logger;
    private readonly ConcurrentDictionary<int, BufferInfo> _buffers = new();
    private readonly ConcurrentDictionary<string, int> _namedBuffers = new();
    private int _nextBufferId = 1;
    private bool _disposed;

    private record BufferInfo(byte[] Data, int Size, BufferUsage Usage, string? Name = null);

    public CpuBufferManager(ILogger<CpuBufferManager> logger)
    {
        _logger = logger;
    }

    public int AllocateBuffer(int size, BufferUsage usage)
    {
        ThrowIfDisposed();

        var id = Interlocked.Increment(ref _nextBufferId);
        var data = new byte[size];
        _buffers[id] = new BufferInfo(data, size, usage);

        _logger.LogDebug("Allocated CPU buffer {Id}: {Size} bytes, usage={Usage}", id, size, usage);
        return id;
    }

    public int GetOrAllocate(string name, int size, BufferUsage usage)
    {
        if (_namedBuffers.TryGetValue(name, out var existingId))
        {
            return existingId;
        }

        var id = AllocateBuffer(size, usage);
        _namedBuffers[name] = id;

        if (_buffers.TryGetValue(id, out var info))
        {
            _buffers[id] = info with { Name = name };
        }

        return id;
    }

    public Task UploadAsync(int bufferId, ReadOnlyMemory<byte> data, CancellationToken ct = default)
    {
        ThrowIfDisposed();
        if (!_buffers.TryGetValue(bufferId, out var info))
            throw new ArgumentException($"Buffer {bufferId} not found", nameof(bufferId));

        data.Span.CopyTo(info.Data);
        return Task.CompletedTask;
    }

    public Task UploadAsync(int bufferId, ReadOnlyMemory<float> data, CancellationToken ct = default)
    {
        var bytes = MemoryMarshal.AsBytes(data.Span).ToArray();
        return UploadAsync(bufferId, bytes, ct);
    }

    public Task<Memory<byte>> DownloadAsync(int bufferId, CancellationToken ct = default)
    {
        ThrowIfDisposed();
        if (!_buffers.TryGetValue(bufferId, out var info))
            throw new ArgumentException($"Buffer {bufferId} not found", nameof(bufferId));

        var copy = new byte[info.Size];
        info.Data.AsSpan().CopyTo(copy);
        return Task.FromResult<Memory<byte>>(copy);
    }

    public Task<Memory<float>> DownloadFloatsAsync(int bufferId, CancellationToken ct = default)
    {
        ThrowIfDisposed();
        if (!_buffers.TryGetValue(bufferId, out var info))
            throw new ArgumentException($"Buffer {bufferId} not found", nameof(bufferId));

        var floats = new float[info.Size / sizeof(float)];
        MemoryMarshal.Cast<byte, float>(info.Data.AsSpan()).CopyTo(floats);
        return Task.FromResult<Memory<float>>(floats);
    }

    /// <summary>Get raw buffer data for CPU compute operations.</summary>
    public Span<float> GetFloatSpan(int bufferId)
    {
        if (!_buffers.TryGetValue(bufferId, out var info))
            throw new ArgumentException($"Buffer {bufferId} not found", nameof(bufferId));
        return MemoryMarshal.Cast<byte, float>(info.Data.AsSpan());
    }

    public bool BufferExists(int bufferId) => _buffers.ContainsKey(bufferId);

    public int GetBufferSize(int bufferId)
    {
        if (!_buffers.TryGetValue(bufferId, out var info))
            throw new ArgumentException($"Buffer {bufferId} not found", nameof(bufferId));
        return info.Size;
    }

    public void ReleaseBuffer(int bufferId)
    {
        if (_buffers.TryRemove(bufferId, out var info))
        {
            if (info.Name != null)
                _namedBuffers.TryRemove(info.Name, out _);

            _logger.LogDebug("Released CPU buffer {Id}", bufferId);
        }
    }

    public void ReleaseAll()
    {
        _buffers.Clear();
        _namedBuffers.Clear();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ReleaseAll();
    }
}
