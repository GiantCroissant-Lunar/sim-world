using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;
using Xunit;

namespace SimWorld.Storage.Provider.RocksDb.Tests;

/// <summary>
/// Tests for storage profile registration and configuration.
/// </summary>
public sealed class StorageProfileTests
{
    [Fact]
    public void StorageProfileOptions_DefaultsToEmbedded()
    {
        var options = new StorageProfileOptions();

        Assert.Equal(StorageProfiles.Embedded, options.Profile);
        Assert.Equal(StorageProviders.LiteDB, options.GetDocumentProvider());
        Assert.Equal(StorageProviders.RocksDb, options.GetGraphProvider());
        Assert.Equal(StorageProviders.RocksDb, options.GetEventProvider());
    }

    [Fact]
    public void StorageProfileOptions_LegacyArango_ReturnsCorrectProviders()
    {
        var options = new StorageProfileOptions
        {
            Profile = StorageProfiles.LegacyArango
        };

        Assert.Equal(StorageProviders.LiteDB, options.GetDocumentProvider());
        Assert.Equal(StorageProviders.ArangoDB, options.GetGraphProvider());
        Assert.Equal(StorageProviders.ArangoDB, options.GetEventProvider());
    }

    [Fact]
    public void StorageProfileOptions_Hybrid_ReturnsCorrectProviders()
    {
        var options = new StorageProfileOptions
        {
            Profile = StorageProfiles.Hybrid
        };

        Assert.Equal(StorageProviders.LiteDB, options.GetDocumentProvider());
        Assert.Equal(StorageProviders.RocksDb, options.GetGraphProvider());
        Assert.Equal(StorageProviders.ArangoDB, options.GetEventProvider());
    }

    [Fact]
    public void StorageProfileOptions_InMemory_ReturnsCorrectProviders()
    {
        var options = new StorageProfileOptions
        {
            Profile = StorageProfiles.InMemory
        };

        Assert.Equal(StorageProviders.InMemory, options.GetDocumentProvider());
        Assert.Equal(StorageProviders.InMemory, options.GetGraphProvider());
        Assert.Equal(StorageProviders.InMemory, options.GetEventProvider());
    }

    [Fact]
    public void StorageProfileOptions_ExplicitOverride_TakesPrecedence()
    {
        var options = new StorageProfileOptions
        {
            Profile = StorageProfiles.Embedded,
            Documents = new ProviderOptions { Provider = StorageProviders.ArangoDB }
        };

        // Override takes precedence
        Assert.Equal(StorageProviders.ArangoDB, options.GetDocumentProvider());
        // Others still use profile defaults
        Assert.Equal(StorageProviders.RocksDb, options.GetGraphProvider());
        Assert.Equal(StorageProviders.RocksDb, options.GetEventProvider());
    }

    [Fact]
    public void StorageProfileOptions_ResolvePath_SubstitutesWorldId()
    {
        var options = new StorageProfileOptions
        {
            BasePath = "data/worlds/{worldId}"
        };

        var path = options.ResolvePath("test-world");
        Assert.Equal("data/worlds/test-world", path);

        var pathWithSub = options.ResolvePath("test-world", "graphs");
        Assert.Equal(Path.Combine("data/worlds/test-world", "graphs"), pathWithSub);
    }

    [Fact]
    public void AddEmbeddedStorageProfile_RegistersFactories()
    {
        var services = new ServiceCollection();
        services.AddEmbeddedStorageProfile();

        var provider = services.BuildServiceProvider();

        // Should have registered the profile options
        var options = provider.GetService<StorageProfileOptions>();
        Assert.NotNull(options);
        Assert.Equal(StorageProfiles.Embedded, options.Profile);

        // Should have registered embedded storage options
        var embeddedOptions = provider.GetService<EmbeddedStorageOptions>();
        Assert.NotNull(embeddedOptions);

        // Should have registered the embedded store factory
        var factory = provider.GetService<EmbeddedStoreFactory>();
        Assert.NotNull(factory);

        // Should have registered graph store factory
        var graphFactory = provider.GetService<IGraphStoreFactory>();
        Assert.NotNull(graphFactory);

        // Should have registered event store factory
        var eventFactory = provider.GetService<IEventStoreFactory>();
        Assert.NotNull(eventFactory);
    }

    [Fact]
    public void AddInMemoryStorageProfile_RegistersFactories()
    {
        var services = new ServiceCollection();
        services.AddInMemoryStorageProfile();

        var provider = services.BuildServiceProvider();

        var options = provider.GetService<StorageProfileOptions>();
        Assert.NotNull(options);
        Assert.Equal(StorageProfiles.InMemory, options.Profile);

        // Should have registered document store factory
        var docFactory = provider.GetService<IDocumentStoreFactory>();
        Assert.NotNull(docFactory);

        // Should have registered graph store factory
        var graphFactory = provider.GetService<IGraphStoreFactory>();
        Assert.NotNull(graphFactory);

        // Should have registered event store factory
        var eventFactory = provider.GetService<IEventStoreFactory>();
        Assert.NotNull(eventFactory);
    }

    [Fact]
    public void InMemoryFactories_CreateStoresForWorld()
    {
        var services = new ServiceCollection();
        services.AddInMemoryStorageProfile();

        var provider = services.BuildServiceProvider();

        var docFactory = provider.GetRequiredService<IDocumentStoreFactory>();
        var graphFactory = provider.GetRequiredService<IGraphStoreFactory>();
        var eventFactory = provider.GetRequiredService<IEventStoreFactory>();

        // Should create stores for a world
        var docStore = docFactory.GetDocumentStore("test-world");
        Assert.NotNull(docStore);

        var graphStore = graphFactory.GetGraphStore("test-world", docStore);
        Assert.NotNull(graphStore);

        var eventStore = eventFactory.GetEventStore("test-world");
        Assert.NotNull(eventStore);

        // Same world ID should return same instance (singleton per world)
        var docStore2 = docFactory.GetDocumentStore("test-world");
        Assert.Same(docStore, docStore2);
    }
}
