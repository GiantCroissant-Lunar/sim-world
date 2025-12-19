using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using GeneratedWorldParameters = SimWorld.Abstractions.Generated.WorldParameters;
using GeneratedCanonicalScale = SimWorld.Abstractions.Generated.CanonicalScale;
using SpaceCanonicalScale = SimWorld.Spatial.Abstractions.CanonicalScale;

namespace SimWorld.Core.Services;

/// <summary>
/// Provides <see cref="WorldPhysicalMetadata"/> by combining data from the
/// world record and its genesis event payload.
/// Per RFC-004 §5.1, this separates physical properties from versioning metadata.
/// </summary>
public sealed class WorldPhysicalMetadataProvider : IWorldPhysicalMetadataProvider
{
    private readonly IWorldRepository _worldRepository;
    private readonly IEventStore _eventStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldPhysicalMetadataProvider"/> class.
    /// </summary>
    /// <param name="worldRepository">Repository for world records.</param>
    /// <param name="eventStore">Event store for querying genesis events.</param>
    public WorldPhysicalMetadataProvider(IWorldRepository worldRepository, IEventStore eventStore)
    {
        _worldRepository = worldRepository ?? throw new ArgumentNullException(nameof(worldRepository));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
    }

    /// <inheritdoc />
    public async Task<WorldPhysicalMetadata?> GetAsync(string worldId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new ArgumentException("World ID cannot be null or empty.", nameof(worldId));
        }

        // Get world record for current tick
        var world = await _worldRepository.GetById(worldId, cancellationToken).ConfigureAwait(false);
        if (world is null)
        {
            return null;
        }

        // Query genesis event to extract WorldParameters (contains CanonicalScale)
        var genesisQuery = new EventQuery
        {
            WorldId = worldId,
            EventTypes = new[] { "Genesis" },
            FromTick = 0,
            ToTick = 0
        };

        var genesisEvents = await _eventStore.QueryEvents(genesisQuery, cancellationToken).ConfigureAwait(false);
        if (genesisEvents.Count == 0)
        {
            return null;
        }

        var genesisEvent = genesisEvents[0];
        var parameters = ExtractWorldParameters(genesisEvent.Payload);
        if (parameters is null)
        {
            return null;
        }

        // Convert Generated.CanonicalScale to Abstractions.Space.CanonicalScale
        var canonicalScale = ConvertToAbstractionsScale(parameters.CanonicalScale);

        return new WorldPhysicalMetadata
        {
            Id = world.Id,
            Name = $"World {world.Id}", // TODO: Add name to World record or genesis payload
            Seed = world.Seed,
            CanonicalScale = canonicalScale,
            CreatedTick = CanonicalTick.Genesis,
            CurrentTick = new CanonicalTick(world.CurrentTick),
            PrimordialVocabularySize = parameters.PrimordialVocabularySize.HasValue
                ? (int)parameters.PrimordialVocabularySize.Value
                : null
        };
    }

    private static GeneratedWorldParameters? ExtractWorldParameters(JsonDocument payload)
    {
        try
        {
            var json = payload.RootElement.GetRawText();
            return GeneratedWorldParameters.FromJson(json);
        }
        catch
        {
            return null;
        }
    }

    private static SpaceCanonicalScale ConvertToAbstractionsScale(GeneratedCanonicalScale generated)
    {
        if (generated is null)
        {
            throw new ArgumentNullException(nameof(generated));
        }

        var worldExtent = generated.WorldExtent is not null
            ? new CanonicalExtent(
                generated.WorldExtent.MinX,
                generated.WorldExtent.MinY,
                generated.WorldExtent.MaxX,
                generated.WorldExtent.MaxY)
            : CanonicalExtent.UnitSquare;

        return new SpaceCanonicalScale
        {
            LengthInMeters = generated.LengthInMeters,
            WorldRadius = new CanonicalLength(generated.WorldRadius),
            GravityInMetersPerSecondSquared = generated.GravityInMetersPerSecondSquared,
            SurfaceArea = generated.SurfaceArea.HasValue
                ? new CanonicalArea(generated.SurfaceArea.Value)
                : null,
            WorldExtent = worldExtent
        };
    }
}
