using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Provider.RocksDb.Graph;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;

namespace SimWorld.Storage.Provider.RocksDb.Contracts;

/// <summary>
/// Runs the IGraphStore contract tests against the LMDB/embedded implementation.
/// </summary>
public class LmdbGraphStoreContractTests : GraphStoreContractTests
{
    private InMemoryKeyValueStore? _kvStore;

    protected override IGraphStore CreateGraphStore()
    {
        _kvStore = new InMemoryKeyValueStore();
        return new LmdbGraphStore(_kvStore, CreateVertexResolver());
    }

    protected override ValueTask DisposeGraphStoreAsync()
    {
        _kvStore?.Dispose();
        return base.DisposeGraphStoreAsync();
    }
}
