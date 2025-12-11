namespace SimWorld.WebGpu;

/// <summary>
/// Base interface for all GPU compute jobs (RFC-013 §4.1).
/// Each GPU operation is a job with defined inputs, outputs, and parameters.
/// </summary>
public interface IGpuJob
{
    /// <summary>Unique job type identifier (e.g., "Tectonics", "Erosion", "Climate").</summary>
    string JobType { get; }

    /// <summary>Parameters for the shader (uniforms).</summary>
    IReadOnlyDictionary<string, object> Parameters { get; }

    /// <summary>Input buffers required by the shader.</summary>
    IReadOnlyList<BufferBinding> InputBuffers { get; }

    /// <summary>Output buffers written by the shader.</summary>
    IReadOnlyList<BufferBinding> OutputBuffers { get; }

    /// <summary>Workgroup dispatch dimensions.</summary>
    (uint X, uint Y, uint Z) DispatchSize { get; }

    /// <summary>Seed for deterministic computation (derived from world seed + tick).</summary>
    uint Seed { get; }
}

/// <summary>
/// Describes how a buffer is bound to a shader.
/// </summary>
/// <param name="Name">Human-readable name for the binding.</param>
/// <param name="BufferId">Buffer ID from IBufferManager.</param>
/// <param name="Offset">Byte offset within the buffer.</param>
/// <param name="Size">Size in bytes.</param>
/// <param name="Usage">How the buffer is used in the shader.</param>
public readonly record struct BufferBinding(
    string Name,
    int BufferId,
    int Offset,
    int Size,
    BufferUsage Usage
);

/// <summary>
/// How a buffer is used in a GPU shader.
/// </summary>
[Flags]
public enum BufferUsage
{
    None = 0,
    Uniform = 1 << 0,
    Storage = 1 << 1,
    StorageReadOnly = 1 << 2,
    CopySrc = 1 << 3,
    CopyDst = 1 << 4
}
