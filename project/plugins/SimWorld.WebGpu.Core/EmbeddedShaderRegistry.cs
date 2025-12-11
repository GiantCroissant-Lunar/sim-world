using System.Collections.Concurrent;
using System.Reflection;

namespace SimWorld.WebGpu.Core;

/// <summary>
/// Shader registry that loads from embedded resources and allows runtime registration.
/// </summary>
public sealed class EmbeddedShaderRegistry : IShaderRegistry
{
    private readonly ConcurrentDictionary<string, string> _shaders = new();
    private readonly List<Assembly> _shaderAssemblies = new();

    public EmbeddedShaderRegistry()
    {
        // Register this assembly for embedded shaders
        _shaderAssemblies.Add(typeof(EmbeddedShaderRegistry).Assembly);
    }

    /// <summary>
    /// Add an assembly to search for embedded shader resources.
    /// </summary>
    public void AddShaderAssembly(Assembly assembly)
    {
        if (!_shaderAssemblies.Contains(assembly))
            _shaderAssemblies.Add(assembly);
    }

    public async Task<string?> GetShaderAsync(string jobType, CancellationToken ct = default)
    {
        // Check registered shaders first
        if (_shaders.TryGetValue(jobType, out var cached))
            return cached;

        // Try to load from embedded resources
        var resourceName = $"Shaders.{jobType.ToLowerInvariant()}.wgsl";

        foreach (var assembly in _shaderAssemblies)
        {
            var names = assembly.GetManifestResourceNames();
            var match = names.FirstOrDefault(n => n.EndsWith(resourceName, StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                using var stream = assembly.GetManifestResourceStream(match);
                if (stream != null)
                {
                    using var reader = new StreamReader(stream);
                    var source = await reader.ReadToEndAsync(ct);
                    _shaders[jobType] = source;
                    return source;
                }
            }
        }

        return null;
    }

    public void RegisterShader(string jobType, string shaderSource)
    {
        _shaders[jobType] = shaderSource;
    }

    public bool HasShader(string jobType)
    {
        if (_shaders.ContainsKey(jobType))
            return true;

        // Check embedded resources
        var resourceName = $"Shaders.{jobType.ToLowerInvariant()}.wgsl";
        return _shaderAssemblies.Any(a =>
            a.GetManifestResourceNames().Any(n =>
                n.EndsWith(resourceName, StringComparison.OrdinalIgnoreCase)));
    }
}
