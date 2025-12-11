namespace SimWorld.WebGpu;

/// <summary>
/// Manages GPU buffer allocation and data transfer (RFC-013 §5.2).
/// </summary>
public interface IBufferManager : IDisposable
{
    /// <summary>Allocate a new GPU buffer.</summary>
    /// <param name="size">Size in bytes.</param>
    /// <param name="usage">Buffer usage flags.</param>
    /// <returns>Buffer ID for referencing in jobs.</returns>
    int AllocateBuffer(int size, BufferUsage usage);

    /// <summary>Get or allocate a named buffer.</summary>
    /// <param name="name">Logical name for the buffer.</param>
    /// <param name="size">Size in bytes (only used if allocating new).</param>
    /// <param name="usage">Buffer usage flags (only used if allocating new).</param>
    /// <returns>Buffer ID.</returns>
    int GetOrAllocate(string name, int size, BufferUsage usage);

    /// <summary>Upload CPU data to GPU buffer.</summary>
    Task UploadAsync(int bufferId, ReadOnlyMemory<byte> data, CancellationToken ct = default);

    /// <summary>Upload float array to GPU buffer.</summary>
    Task UploadAsync(int bufferId, ReadOnlyMemory<float> data, CancellationToken ct = default);

    /// <summary>Download GPU buffer to CPU.</summary>
    Task<Memory<byte>> DownloadAsync(int bufferId, CancellationToken ct = default);

    /// <summary>Download GPU buffer as float array.</summary>
    Task<Memory<float>> DownloadFloatsAsync(int bufferId, CancellationToken ct = default);

    /// <summary>Check if a buffer exists.</summary>
    bool BufferExists(int bufferId);

    /// <summary>Get buffer size in bytes.</summary>
    int GetBufferSize(int bufferId);

    /// <summary>Release a buffer.</summary>
    void ReleaseBuffer(int bufferId);

    /// <summary>Release all buffers.</summary>
    void ReleaseAll();
}
