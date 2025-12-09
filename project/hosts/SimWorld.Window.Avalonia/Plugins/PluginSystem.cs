using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using PluginArchi.Contracts;
using PluginArchi.Extensibility.Abstractions;

namespace SimWorld.Window.Avalonia.Plugins;

internal sealed class PluginArchiRegistryAdapter : IRegistry
{
    private readonly IPluginRegistry _pluginRegistry;

    public PluginArchiRegistryAdapter(IPluginRegistry pluginRegistry)
    {
        _pluginRegistry = pluginRegistry ?? throw new ArgumentNullException(nameof(pluginRegistry));
    }

    public T Get<T>()
    {
        return Get<T>(SelectionMode.Default);
    }

    public T Get<T>(SelectionMode mode)
    {
        var services = GetAll<T>().ToList();

        if (services.Count == 0)
        {
            throw new InvalidOperationException($"No implementations of {typeof(T).FullName} are registered in the plugin registry.");
        }

        return mode switch
        {
            SelectionMode.Default or SelectionMode.One => services.Count == 1
                ? services[0]
                : throw new InvalidOperationException($"Expected exactly one implementation of {typeof(T).FullName}, but found {services.Count} implementations."),
            SelectionMode.HighestPriority => services[0],
            SelectionMode.All => services[0],
            _ => services[0]
        };
    }

    public IEnumerable<T> GetAll<T>()
    {
        return _pluginRegistry.GetPlugins<object>().OfType<T>();
    }
}

internal static class PluginEnvironment
{
    public static IPluginHost? PluginHost { get; set; }
}

public static class PluginSystemServiceCollectionExtensions
{
    public static IServiceCollection AddPluginSystem(
        this IServiceCollection services,
        IPluginRegistry pluginRegistry)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));
        if (pluginRegistry is null) throw new ArgumentNullException(nameof(pluginRegistry));

        services.AddSingleton<IRegistry>(_ => new PluginArchiRegistryAdapter(pluginRegistry));

        return services;
    }
}
