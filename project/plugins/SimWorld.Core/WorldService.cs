using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Core.Events.Versioning;
using SimWorld.EventSourcing;
using SimWorld.Time;

namespace SimWorld.Core;

/// <summary>
/// Domain service responsible for creating new worlds and emitting their
/// corresponding genesis events.
/// </summary>
public sealed class WorldService
{
    private readonly IWorldRepository _worldRepository;
    private readonly IEventStore _eventStore;
    private readonly ICanonicalClock _clock;
    private readonly IEventVersionProvider? _versionProvider;
    private readonly IWorldMetadataStore? _metadataStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldService"/> class.
    /// </summary>
    /// <param name="worldRepository">Repository used to persist world records.</param>
    /// <param name="eventStore">Event store used to append world events.</param>
    /// <param name="clock">Canonical clock used for simulation time.</param>
    /// <exception cref="ArgumentNullException">Thrown when any dependency is <c>null</c>.</exception>
    public WorldService(IWorldRepository worldRepository, IEventStore eventStore, ICanonicalClock clock)
        : this(worldRepository, eventStore, clock, null, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldService"/> class with versioning support.
    /// </summary>
    /// <param name="worldRepository">Repository used to persist world records.</param>
    /// <param name="eventStore">Event store used to append world events.</param>
    /// <param name="clock">Canonical clock used for simulation time.</param>
    /// <param name="versionProvider">Optional provider for schema version assignment.</param>
    /// <param name="metadataStore">Optional store for world metadata persistence.</param>
    /// <exception cref="ArgumentNullException">Thrown when required dependencies are <c>null</c>.</exception>
    public WorldService(
        IWorldRepository worldRepository,
        IEventStore eventStore,
        ICanonicalClock clock,
        IEventVersionProvider? versionProvider,
        IWorldMetadataStore? metadataStore)
    {
        _worldRepository = worldRepository ?? throw new ArgumentNullException(nameof(worldRepository));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _versionProvider = versionProvider;
        _metadataStore = metadataStore;
    }

    /// <summary>
    /// Creates a new world and emits its genesis event.
    /// </summary>
    /// <param name="parameters">World creation parameters.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The persisted <see cref="World"/> record.</returns>
    public async Task<World> CreateWorldAsync(WorldParameters parameters, CancellationToken cancellationToken = default)
    {
        if (parameters is null)
        {
            throw new ArgumentNullException(nameof(parameters));
        }

        if (parameters.Seed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(parameters), "Seed must be greater than zero.");
        }

        if (parameters.PlateCount < 4)
        {
            throw new ArgumentOutOfRangeException(nameof(parameters), "Plate count must be at least 4.");
        }

        if (parameters.SpeciesCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(parameters), "Species count must be at least 1.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var worldId = $"world_{Guid.NewGuid():N}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var currentTick = _clock.CurrentTick.Value;

        var world = new World
        {
            Id = worldId,
            Seed = parameters.Seed,
            CurrentTick = currentTick,
            CurrentPhase = "Geological",
            GenesisHash = string.Empty,
            CurrentHash = string.Empty,
            CreatedAt = now,
            UpdatedAt = now
        };

        // Prepare genesis event payload from the world parameters.
        using var payloadJson = JsonDocument.Parse(JsonSerializer.Serialize(parameters));

        // Use version provider if available, otherwise default to version 1
        var schemaVersion = _versionProvider?.GetCurrentVersion("Genesis") ?? 1;

        var genesisEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = schemaVersion,
            Tick = currentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Genesis",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = payloadJson,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = "Genesis event",
            SignificanceScore = 10
        };

        // Append genesis event, allowing the event store to compute its hash chain values.
        var appendedEvent = await _eventStore.AppendEvent(genesisEvent, cancellationToken).ConfigureAwait(false);

        // Update world hash fields based on the appended genesis event.
        world = world with
        {
            GenesisHash = appendedEvent.Hash,
            CurrentHash = appendedEvent.Hash
        };

        // Persist world record.
        var persisted = await _worldRepository.Create(world, cancellationToken).ConfigureAwait(false);

        // Create and persist world metadata if metadata store is available
        if (_metadataStore is not null)
        {
            var metadata = new WorldMetadata
            {
                WorldId = worldId,
                CreatedWithVersion = _versionProvider?.ApplicationVersion ?? "0.0.0",
                EventSchemaVersions = new Dictionary<string, int>
                {
                    ["Genesis"] = schemaVersion
                },
                EntitySchemaVersions = new Dictionary<string, int>(),
                MigrationHistory = new List<MigrationRecord>()
            };

            await _metadataStore.SaveMetadataAsync(metadata, cancellationToken).ConfigureAwait(false);
        }

        return persisted;
    }
}
