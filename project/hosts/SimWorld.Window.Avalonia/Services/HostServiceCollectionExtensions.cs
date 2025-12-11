using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Species.Abstractions;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Space;
using SimWorld.Culture.Abstractions;
using SimWorld.EventSourcing;
using SimWorld.Host.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Settlement;
using SimWorld.Storage.ArangoDB;
using SimWorld.Window.Avalonia.Services.InMemory;
using SimWorld.Window.Avalonia.Services.KeyboardShortcuts;
using SimWorld.Window.Avalonia.Services.Settings;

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
        services.AddSingleton<InMemorySpeciesRepository>();
        services.AddSingleton<InMemoryPrimordialLexemeRepository>();
        services.AddSingleton<InMemoryCultureRepository>();
        services.AddSingleton<InMemorySettlementRepository>();
        services.AddSingleton<InMemoryLanguageRepository>();

        // Register interfaces pointing to the in-memory implementations
        services.AddSingleton<IEventStoreRepository>(sp => sp.GetRequiredService<InMemoryEventStoreRepository>());
        services.AddSingleton<IWorldRepository>(sp => sp.GetRequiredService<InMemoryWorldRepository>());
        services.AddSingleton<IRegionRepository>(sp => sp.GetRequiredService<InMemoryRegionRepository>());
        services.AddSingleton<ISpeciesRepository>(sp => sp.GetRequiredService<InMemorySpeciesRepository>());
        services.AddSingleton<IPrimordialLexemeRepository>(sp => sp.GetRequiredService<InMemoryPrimordialLexemeRepository>());
        services.AddSingleton<ICultureRepository>(sp => sp.GetRequiredService<InMemoryCultureRepository>());
        services.AddSingleton<ISettlementRepository>(sp => sp.GetRequiredService<InMemorySettlementRepository>());
        services.AddSingleton<ILanguageRepository>(sp => sp.GetRequiredService<InMemoryLanguageRepository>());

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

    /// <summary>
    /// Adds the ArangoDB-backed world state reader with all required dependencies.
    /// This is the production setup for RFC-014 Phase 2.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Configuration containing ArangoDB connection settings.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddArangoWorldStateReader(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind ArangoDB options from configuration
        var arangoSection = configuration.GetSection("ArangoDB");
        var options = new ArangoDbOptions
        {
            Url = arangoSection["Url"] ?? "http://localhost:8529",
            Database = arangoSection["Database"] ?? "simworld",
            Username = arangoSection["Username"],
            Password = arangoSection["Password"]
        };

        // Register ArangoDbContext as singleton
        services.AddSingleton(options);
        services.AddSingleton<ArangoDbContext>();

        // Register ArangoDB repositories (from SimWorld.Storage.ArangoDB)
        services.AddSimWorldArangoRepositories();

        // Register EventStore which wraps IEventStoreRepository
        services.AddSingleton<IEventStore, EventStore>();

        // For now, back ISpeciesRepository with in-memory storage even when using ArangoDB
        services.AddSingleton<InMemorySpeciesRepository>();
        services.AddSingleton<ISpeciesRepository>(sp => sp.GetRequiredService<InMemorySpeciesRepository>());

        // Register the ProjectedWorldStateReader
        services.AddProjectedWorldStateReader();

        return services;
    }

    /// <summary>
    /// Adds Phase 3 services: settings, themes, and keyboard shortcuts.
    /// RFC-014 Phase 3: Polish features.
    /// </summary>
    public static IServiceCollection AddPhase3Services(this IServiceCollection services)
    {
        // Settings service for user preferences persistence
        services.AddSingleton<ISettingsService, JsonSettingsService>();

        // Theme service for dark/light switching
        services.AddSingleton<ThemeService>();

        // Keyboard shortcut service
        services.AddSingleton<KeyboardShortcutService>();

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
