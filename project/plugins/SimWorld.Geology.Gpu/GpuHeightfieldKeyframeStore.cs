using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SimWorld.Geology.Abstractions;
using SimWorld.WebGpu;

namespace SimWorld.Geology.Gpu;

/// <summary>
/// GPU-backed implementation of <see cref="IHeightfieldKeyframeStore"/> (RFC-015 §7.2).
/// Manages heightfield buffers for terrain keyframes with GPU memory.
/// </summary>
public class GpuHeightfieldKeyframeStore : IHeightfieldKeyframeStore
{
    private readonly IBufferManager _bufferManager;
    private readonly ITerrainKeyframeService _keyframeService;
    private readonly HeightfieldImporter _importer;
    private readonly ILogger<GpuHeightfieldKeyframeStore> _logger;

    private readonly ConcurrentDictionary<string, KeyframeBufferInfo> _loadedKeyframes = new();

    private record KeyframeBufferInfo(
        int BufferId,
        int Width,
        int Height,
        DateTime LoadedAt);

    public GpuHeightfieldKeyframeStore(
        IBufferManager bufferManager,
        ITerrainKeyframeService keyframeService,
        HeightfieldImporter importer,
        ILogger<GpuHeightfieldKeyframeStore> logger)
    {
        _bufferManager = bufferManager;
        _keyframeService = keyframeService;
        _importer = importer;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<KeyframeBuffer> GetKeyframeBufferAsync(string keyframeId, CancellationToken cancellationToken = default)
    {
        if (_loadedKeyframes.TryGetValue(keyframeId, out var info))
        {
            return Task.FromResult(new KeyframeBuffer
            {
                BufferId = info.BufferId,
                Width = info.Width,
                Height = info.Height,
                IsGpuResident = true
            });
        }

        return Task.FromException<KeyframeBuffer>(new InvalidOperationException(
            $"Keyframe buffer not loaded: {keyframeId}. Call StoreKeyframeDataAsync first."));
    }

    /// <inheritdoc />
    public async Task PreloadIntervalAsync(string worldId, long tick, CancellationToken cancellationToken = default)
    {
        var (previous, next, _) = _keyframeService.GetActiveInterval(worldId, tick);

        var tasks = new List<Task>();

        if (previous is not null && !_loadedKeyframes.ContainsKey(previous.Id))
        {
            _logger.LogDebug("Preloading previous keyframe buffer: {Id}", previous.Id);
            // In a real implementation, this would trigger loading from external source
        }

        if (next is not null && !_loadedKeyframes.ContainsKey(next.Id))
        {
            _logger.LogDebug("Preloading next keyframe buffer: {Id}", next.Id);
            // In a real implementation, this would trigger loading from external source
        }

        await Task.WhenAll(tasks);
    }

    /// <inheritdoc />
    public void ReleaseKeyframeBuffer(string keyframeId)
    {
        if (_loadedKeyframes.TryRemove(keyframeId, out var info))
        {
            _bufferManager.ReleaseBuffer(info.BufferId);
            _logger.LogDebug("Released keyframe buffer: {Id}", keyframeId);
        }
    }

    /// <inheritdoc />
    public async Task StoreKeyframeDataAsync(
        string keyframeId,
        float[] heightfieldData,
        int width,
        int height,
        CancellationToken cancellationToken = default)
    {
        // Get or create the keyframe to associate with
        var keyframe = await _keyframeService.GetKeyframeAsync(keyframeId, cancellationToken);

        int bufferId;
        if (keyframe is not null)
        {
            bufferId = await _importer.ImportKeyframeAsync(keyframe, heightfieldData, width, height, cancellationToken);
        }
        else
        {
            var (id, _) = await _importer.ImportAsync(heightfieldData, width, height, $"keyframe_{keyframeId}", cancellationToken);
            bufferId = id;
        }

        var info = new KeyframeBufferInfo(bufferId, width, height, DateTime.UtcNow);
        _loadedKeyframes[keyframeId] = info;

        _logger.LogInformation(
            "Stored keyframe buffer {Id}: {Width}x{Height}, buffer={BufferId}",
            keyframeId, width, height, bufferId);
    }

    /// <inheritdoc />
    public bool IsKeyframeLoaded(string keyframeId) => _loadedKeyframes.ContainsKey(keyframeId);

    /// <summary>
    /// Get the buffer ID for a loaded keyframe (for use in GPU jobs).
    /// </summary>
    public int? GetBufferId(string keyframeId)
    {
        return _loadedKeyframes.TryGetValue(keyframeId, out var info) ? info.BufferId : null;
    }

    /// <summary>
    /// Get dimensions of a loaded keyframe buffer.
    /// </summary>
    public (int Width, int Height)? GetDimensions(string keyframeId)
    {
        return _loadedKeyframes.TryGetValue(keyframeId, out var info) ? (info.Width, info.Height) : null;
    }

    /// <summary>
    /// Release all loaded keyframe buffers.
    /// </summary>
    public void ReleaseAll()
    {
        foreach (var keyframeId in _loadedKeyframes.Keys.ToList())
        {
            ReleaseKeyframeBuffer(keyframeId);
        }
    }
}
