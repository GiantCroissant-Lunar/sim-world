using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Space;
using SimWorld.EventSourcing;
using SimWorld.Host.Abstractions;
using SimWorld.Window.Avalonia.Services.InMemory;

namespace SimWorld.Window.Avalonia.Services;

/// <summary>
/// Extension methods for registering host services with DI.
/// </summary>
public static class HostServiceCollectionExtensions
{
    /// <summary>
    /// Adds the projected world state reader backed by domain services.
    /// Requires IEventStore, IWorldRepository, and IRegionRepository to be registered.
    /// </summary>
    public static IServiceCollection AddProjectedWorldStateReader(this IServiceCollection services)
    {
        services.AddSingleton<IWorldStateReader, ProjectedWorldStateReader>();
        return services;
    }

    /// <summary>
    /// Adds the fake world state reader for development/testing.
    /// </summary>
    public static IServiceCollection AddFakeWorldStateReader(this IServiceCollection services, string jsonPath = "")
    {
        services.AddSingleton<IWorldStateReader>(_ => new FakeWorldStateReader(jsonPath));
        return services;
    }

    /// <summary>
    /// Adds in-memory repositories for development without a database.
    /// </summary>
    public static IServiceCollection AddInMemoryRepositories(this IServiceCollection services)
    {
        // Register in-memory implementations as singletons
        services.AddSingleton<InMemoryEventStoreRepository>();
        services.AddSingleton<InMemoryWorldRepository>();
        services.AddSingleton<InMemoryRegionRepository>();

        // Register interfaces pointing to the in-memory implementations
        services.AddSingleton<IEventStoreRepository>(sp => sp.GetRequiredService<InMemoryEventStoreRepository>());
        services.AddSingleton<IWorldRepository>(sp => sp.GetRequiredService<InMemoryWorldRepository>());
        services.AddSingleton<IRegionRepository>(sp => sp.GetRequiredService<InMemoryRegionRepository>());

        // Register the EventStore which wraps IEventStoreRepository
        services.AddSingleton<IEventStore, EventStore>();

        return services;
    }

    /// <summary>
    /// Adds the projected world state reader with in-memory backing stores.
    /// This is the recommended setup for development without a database.
    /// </summary>
    public static IServiceCollection AddInMemoryProjectedWorldStateReader(this IServiceCollection services, bool seedSampleData = true)
    {
        services.AddInMemoryRepositories();
        services.AddProjectedWorldStateReader();

        if (seedSampleData)
        {
            // Register a hosted service to seed data on startup
            services.AddSingleton<IDataSeeder, InMemoryDataSeederService>();
        }

        return services;
    }

    /// <summary>
    /// Adds all projectors for state materialization.
    /// </summary>
    public static IServiceCollection AddProjectors(this IServiceCollection services)
    {
        // Register WorldStateProjector which implements IProjector
        services.AddSingleton<SimWorld.Projectors.WorldStateProjector>();
        services.AddSingleton<IProjector>(sp => sp.GetRequiredService<SimWorld.Projectors.WorldStateProjector>());

        return services;
    }
}

/// <summary>
/// Interface for data seeders.
/// </summary>
public interface IDataSeeder
{
    /// <summary>
    /// Seeds initial data.
    /// </summary>
    Task SeedAsync();
}

/// <summary>
/// Service that seeds in-memory stores with sample data.
/// </summary>
public class InMemoryDataSeederService : IDataSeeder
{
    private readonly IWorldRepository _worldRepository;
    private readonly IRegionRepository _regionRepository;
    private readonly IEventStore _eventStore;

    public InMemoryDataSeederService(
        IWorldRepository worldRepository,
        IRegionRepository regionRepository,
        IEventStore eventStore)
    {
        _worldRepository = worldRepository;
        _regionRepository = regionRepository;
        _eventStore = eventStore;
    }

    public async Task SeedAsync()
    {
        await InMemoryDataSeeder.SeedAsync(_worldRepository, _regionRepository, _eventStore);
    }
}
