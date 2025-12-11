using Microsoft.Extensions.DependencyInjection;
using SimWorld.WebGpu.Core;

namespace SimWorld.Climate.Gpu;

/// <summary>
/// Extension methods for registering climate GPU services.
/// </summary>
public static class ClimateGpuServiceCollectionExtensions
{
    /// <summary>
    /// Add climate GPU compute services.
    /// </summary>
    public static IServiceCollection AddClimateGpu(this IServiceCollection services)
    {
        services.AddSingleton<IClimateShaderRegistrar, ClimateShaderRegistrar>();
        services.AddHostedService<ClimateShaderRegistrarHostedService>();
        return services;
    }
}

/// <summary>
/// Registers climate shaders with the shader registry.
/// </summary>
public interface IClimateShaderRegistrar
{
    void RegisterShaders(IShaderRegistry registry);
}

internal class ClimateShaderRegistrar : IClimateShaderRegistrar
{
    public void RegisterShaders(IShaderRegistry registry)
    {
        if (registry is EmbeddedShaderRegistry embeddedRegistry)
        {
            embeddedRegistry.AddShaderAssembly(typeof(ClimateShaderRegistrar).Assembly);
        }
    }
}

internal class ClimateShaderRegistrarHostedService : Microsoft.Extensions.Hosting.IHostedService
{
    private readonly IClimateShaderRegistrar _registrar;
    private readonly IShaderRegistry _registry;

    public ClimateShaderRegistrarHostedService(IClimateShaderRegistrar registrar, IShaderRegistry registry)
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
