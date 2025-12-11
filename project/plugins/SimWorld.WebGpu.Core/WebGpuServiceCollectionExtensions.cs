using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SimWorld.WebGpu;

namespace SimWorld.WebGpu.Core;

/// <summary>
/// Extension methods for registering WebGPU services (RFC-013).
/// Currently uses CPU fallback; native WebGPU via Silk.NET planned for future.
/// </summary>
public static class WebGpuServiceCollectionExtensions
{
    /// <summary>
    /// Add GPU compute services to the service collection.
    /// Currently uses CPU fallback implementation (RFC-013 §10.2).
    /// </summary>
    public static IServiceCollection AddGpuCompute(this IServiceCollection services)
    {
        services.TryAddSingleton<CpuBufferManager>();
        services.TryAddSingleton<IBufferManager>(sp => sp.GetRequiredService<CpuBufferManager>());
        services.TryAddSingleton<EmbeddedShaderRegistry>();
        services.TryAddSingleton<IShaderRegistry>(sp => sp.GetRequiredService<EmbeddedShaderRegistry>());
        services.TryAddSingleton<CpuJobScheduler>();
        services.TryAddSingleton<IGpuJobScheduler>(sp => sp.GetRequiredService<CpuJobScheduler>());

        return services;
    }

    /// <summary>
    /// Add GPU compute with a custom job scheduler.
    /// </summary>
    public static IServiceCollection AddGpuCompute<TScheduler>(this IServiceCollection services)
        where TScheduler : class, IGpuJobScheduler
    {
        services.TryAddSingleton<CpuBufferManager>();
        services.TryAddSingleton<IBufferManager>(sp => sp.GetRequiredService<CpuBufferManager>());
        services.TryAddSingleton<EmbeddedShaderRegistry>();
        services.TryAddSingleton<IShaderRegistry>(sp => sp.GetRequiredService<EmbeddedShaderRegistry>());
        services.TryAddSingleton<TScheduler>();
        services.TryAddSingleton<IGpuJobScheduler>(sp => sp.GetRequiredService<TScheduler>());

        return services;
    }
}
