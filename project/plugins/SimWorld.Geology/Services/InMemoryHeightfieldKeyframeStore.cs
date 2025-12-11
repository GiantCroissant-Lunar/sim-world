using System.Collections.Concurrent;
using SimWorld.Geology.Abstractions;

namespace SimWorld.Geology.Services;

/// <summary>
/// In-memory implementation of <see cref="IHeightfieldKeyframeStore"/> for development and testing.
/// </summary>
/// <remarks>
/// This implementation stores heightfield data in CPU memory. For production use with
/// large terrains, a GPU-backed implementation should be used (see RFC-013).
/// </remarks>
public class InMemoryHeightfieldKeyframeStore : IHeightfieldKeyframeStore
{
    private readonly ConcurrentDictionary<string, HeightfieldData> _heightfields = new();
    private readonly ITerrainKeyframeService _keyframeService;
    private int _nextBufferId = 1;

    public InMemoryHeightfieldKeyframeStore(ITerrainKeyframeService keyframeService)
    {
        _keyframeService = keyframeService;
    }

    /// <inheritdoc />
    public Task<KeyframeBuffer> GetKeyframeBufferAsync(string keyframeId, CancellationToken cancellationToken = default)
    {
        if (_heightfields.TryGetValue(keyframeId, out var data))
        {
            return Task.FromResult(data.BufferRef);
        }

        throw new InvalidOperationException($"Heightfield data not found for keyframe: {keyframeId}");
    }

    /// <inheritdoc />
    public async Task PreloadIntervalAsync(string worldId, long tick, CancellationToken cancellationToken = default)
    {
        var (previous, next, _) = _keyframeService.GetActiveInterval(worldId, tick);

        var tasks = new List<Task>();

        if (previous is not null && !_heightfields.ContainsKey(previous.Id))
        {
            // In a real implementation, this would load from disk/network
            // For now, we just ensure the entry exists
        }

        if (next is not null && !_heightfields.ContainsKey(next.Id))
        {
            // In a real implementation, this would load from disk/network
        }

        await Task.WhenAll(tasks);
    }

    /// <inheritdoc />
    public void ReleaseKeyframeBuffer(string keyframeId)
    {
        _heightfields.TryRemove(keyframeId, out _);
    }

    /// <inheritdoc />
    public Task StoreKeyframeDataAsync(
        string keyframeId,
        float[] heightfieldData,
        int width,
        int height,
        CancellationToken cancellationToken = default)
    {
        var bufferId = Interlocked.Increment(ref _nextBufferId);

        var bufferRef = new KeyframeBuffer
        {
            BufferId = bufferId,
            Width = width,
            Height = height,
            IsGpuResident = false,
            CpuData = heightfieldData
        };

        var data = new HeightfieldData
        {
            KeyframeId = keyframeId,
            Width = width,
            Height = height,
            Data = heightfieldData,
            BufferRef = bufferRef
        };

        _heightfields[keyframeId] = data;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public bool IsKeyframeLoaded(string keyframeId) => _heightfields.ContainsKey(keyframeId);

    private record HeightfieldData
    {
        public required string KeyframeId { get; init; }
        public required int Width { get; init; }
        public required int Height { get; init; }
        public required float[] Data { get; init; }
        public required KeyframeBuffer BufferRef { get; init; }
    }
}
