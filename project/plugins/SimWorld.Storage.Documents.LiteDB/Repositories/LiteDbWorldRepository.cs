using SimWorld.Abstractions;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

public sealed class LiteDbWorldRepository : IWorldRepository
{
    private readonly WorldDocumentRepositoryLiteDb _repository;

    public LiteDbWorldRepository(WorldDocumentRepositoryLiteDb repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<World> Create(World world, CancellationToken cancellationToken = default)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        await _repository.UpsertAsync(world.Id, world, cancellationToken).ConfigureAwait(false);
        return world;
    }

    public Task<World?> GetById(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public Task Update(World world, CancellationToken cancellationToken = default)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        return _repository.UpsertAsync(world.Id, world, cancellationToken);
    }

    public Task<bool> Exists(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return _repository.ExistsAsync(id, cancellationToken);
    }
}
