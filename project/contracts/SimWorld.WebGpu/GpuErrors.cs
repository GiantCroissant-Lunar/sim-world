namespace SimWorld.WebGpu;

/// <summary>
/// Base class for GPU errors (RFC-013 §10.1).
/// </summary>
public abstract record GpuError(string Message);

/// <summary>
/// GPU device was lost (e.g., driver crash, TDR).
/// </summary>
public record DeviceLostError(string Message, string Reason) : GpuError(Message);

/// <summary>
/// GPU ran out of memory.
/// </summary>
public record OutOfMemoryError(string Message, long RequestedBytes) : GpuError(Message);

/// <summary>
/// Shader failed to compile.
/// </summary>
public record ShaderCompilationError(string Message, string ShaderName, string Details) : GpuError(Message);

/// <summary>
/// Validation error from WebGPU API.
/// </summary>
public record ValidationError(string Message, string Details) : GpuError(Message);
