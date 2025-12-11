namespace SimWorld.WebGpu.Core;

/// <summary>
/// Registry for WGSL shader sources.
/// Implementations can load from embedded resources, files, or other sources.
/// </summary>
public interface IShaderRegistry
{
    /// <summary>
    /// Get shader source code for a job type.
    /// </summary>
    /// <param name="jobType">The job type identifier (e.g., "Erosion", "Tectonics").</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>WGSL shader source code, or null if not found.</returns>
    Task<string?> GetShaderAsync(string jobType, CancellationToken ct = default);

    /// <summary>
    /// Register a shader for a job type.
    /// </summary>
    void RegisterShader(string jobType, string shaderSource);

    /// <summary>
    /// Check if a shader exists for a job type.
    /// </summary>
    bool HasShader(string jobType);
}
