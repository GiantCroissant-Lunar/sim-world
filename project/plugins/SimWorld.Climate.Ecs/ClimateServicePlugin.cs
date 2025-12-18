using System;
using System.Threading;
using System.Threading.Tasks;
using PluginArchi.Extensibility.Abstractions;

namespace SimWorld.Climate.Services;

[Plugin("simworld.climate.service", Name = "SimWorld Climate Service", Description = "Provides SimWorld climate service implementation.", Tags = "simworld,climate")]
public sealed class ClimateServicePlugin : ILifecyclePlugin, IService
{
    private IService? _inner;

    public ClimateServicePlugin()
    {
        Descriptor = new PluginDescriptor
        {
            Id = "simworld.climate.service",
            Name = "SimWorld Climate Service",
            Description = "Provides SimWorld climate service implementation.",
            Version = typeof(ClimateServicePlugin).Assembly.GetName().Version,
            Tags = new[] { "simworld", "climate" }
        };
    }

    public IPluginDescriptor Descriptor { get; }

    public ValueTask InitializeAsync(IPluginContext context, CancellationToken ct = default)
    {
        if (context is null) throw new ArgumentNullException(nameof(context));

        var climateView = context.Services.GetService(typeof(SimWorld.Abstractions.Ecs.IClimateView)) as SimWorld.Abstractions.Ecs.IClimateView;
        if (climateView is null)
        {
            _inner = null;
            return ValueTask.CompletedTask;
        }

        IService service = new Service(climateView);
        var resilience = context.Services.GetService(typeof(global::Plate.Resilience.IResilienceService)) as global::Plate.Resilience.IResilienceService;
        var policyProvider = context.Services.GetService(typeof(global::Plate.Resilience.IResiliencePolicyProvider)) as global::Plate.Resilience.IResiliencePolicyProvider;

        if (resilience is not null && policyProvider is not null)
        {
            service = new IServiceResilienceDecorator(service, resilience, policyProvider);
        }

        _inner = service;
        return ValueTask.CompletedTask;
    }

    public ValueTask ShutdownAsync(CancellationToken ct = default)
    {
        _inner = null;
        return ValueTask.CompletedTask;
    }

    public Task<SimWorld.Abstractions.Ecs.ClimateData?> GetClimateForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default)
    {
        return GetInner().GetClimateForRegionAsync(regionId, tick, ct);
    }

    public Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(
        long tick,
        CancellationToken ct = default)
    {
        return GetInner().GetRegionsInDroughtAsync(tick, ct);
    }

    public Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
        long tick,
        double? minTemp,
        double? maxTemp,
        CancellationToken ct = default)
    {
        return GetInner().GetRegionsWithExtremeTempsAsync(tick, minTemp, maxTemp, ct);
    }

    private IService GetInner()
    {
        if (_inner is null)
        {
            throw new InvalidOperationException("SimWorld Climate plugin is not initialized. Ensure IClimateView is registered in the plugin host's service provider before plugin initialization.");
        }

        return _inner;
    }
}
