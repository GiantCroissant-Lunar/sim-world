using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Geology.Abstractions;
using SimWorld.WebGpu.Core;

namespace SimWorld.Geology.Gpu;

/// <summary>
/// Extension methods for registering geology GPU services.
/// </summary>
public static class GeologyGpuServiceCollectionExtensions
{
    /// <summary>
    /// Add geology GPU compute services.
    /// </summary>
    public static IServiceCollection AddGeologyGpu(this IServiceCollection services)
    {
        // Register shaders from this assembly
        services.AddSingleton<IGeologyShaderRegistrar, GeologyShaderRegistrar>();

        // Ensure shader registrar runs on startup
        services.AddHostedService<GeologyShaderRegistrarHostedService>();

        // Register heightfield importer (RFC-015)
        services.AddSingleton<HeightfieldImporter>();

        // Register GPU-backed keyframe store (RFC-015)
        services.AddSingleton<IHeightfieldKeyframeStore, GpuHeightfieldKeyframeStore>();

        return services;
    }
}

/// <summary>
/// Registers geology shaders with the shader registry.
/// </summary>
public interface IGeologyShaderRegistrar
{
    void RegisterShaders(IShaderRegistry registry);
}

internal class GeologyShaderRegistrar : IGeologyShaderRegistrar
{
    public void RegisterShaders(IShaderRegistry registry)
    {
        // Register embedded shaders
        if (registry is EmbeddedShaderRegistry embeddedRegistry)
        {
            embeddedRegistry.AddShaderAssembly(typeof(GeologyShaderRegistrar).Assembly);
        }
    }
}

[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal class GeologyShaderRegistrarHostedService : Microsoft.Extensions.Hosting.IHostedService
{
    private readonly IGeologyShaderRegistrar _registrar;
    private readonly IShaderRegistry _registry;

    public GeologyShaderRegistrarHostedService(IGeologyShaderRegistrar registrar, IShaderRegistry registry)
    {
        _registrar = registrar;
        _registry = registry;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _registrar.RegisterShaders(_registry);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
