using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Spatial.Abstractions;
using SimWorld.Core.Utilities;
using SimWorld.Language.Primordial;
using SpaceTerrainType = SimWorld.Spatial.Abstractions.TerrainType;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;
using PrimordialSpeciesType = SimWorld.Language.Primordial.SpeciesType;
using SpeciesEntity = SimWorld.Species.Abstractions.Species;
using SpeciesCharacteristics = SimWorld.Species.Abstractions.SpeciesCharacteristics;
using SpeciesBehavior = SimWorld.Species.Abstractions.SpeciesBehavior;

namespace SimWorld.Core.Services;

public sealed record TerrainCellClassification(
    SpaceTerrainType Type,
    CanonicalLength Elevation,
    bool HasRiver,
    bool IsVolcanic,
    bool IsCoastal);

public sealed record SpeciesGenerationRequest(
    string Id,
    PrimordialSpeciesType Type,
    SpeciesCharacteristics Characteristics,
    SpeciesBehavior Behavior,
    IReadOnlyList<string> PreferredHabitats,
    bool IsIntelligent,
    bool CanFly,
    bool IsAquatic);

public sealed class WorldGenerationService
{
    private readonly PrimordialWorldNamingService _primordialWorldNamingService;

    public WorldGenerationService(PrimordialWorldNamingService primordialWorldNamingService)
    {
        _primordialWorldNamingService = primordialWorldNamingService
            ?? throw new ArgumentNullException(nameof(primordialWorldNamingService));
    }

    public Task<TerrainFeature> GenerateTerrainFeatureAsync(
        string worldId,
        BuildWorldBridge.BuildWorldVoronoiCell cell,
        SpaceTerrainType terrainType,
        AbstractionsCanonicalTick formedTick,
        CanonicalLength elevation,
        bool hasRiver,
        bool isVolcanic,
        bool isCoastal,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new ArgumentException("World ID cannot be null or whitespace.", nameof(worldId));
        }

        if (cell == null)
        {
            throw new ArgumentNullException(nameof(cell));
        }

        var region = BuildWorldBridge.ToRegionGeometry(cell, worldId);

        return _primordialWorldNamingService.CreateTerrainFeatureAsync(
            worldId,
            region.RegionId,
            terrainType,
            formedTick,
            new Point2D<CanonicalLength>(region.Site.X, region.Site.Y),
            elevation,
            hasRiver,
            isVolcanic,
            isCoastal,
            region.Area,
            cancellationToken);
    }

    public async Task<IReadOnlyList<TerrainFeature>> GenerateTerrainFeaturesAsync(
        string worldId,
        IReadOnlyList<BuildWorldBridge.BuildWorldVoronoiCell> cells,
        Func<BuildWorldBridge.BuildWorldVoronoiCell, TerrainCellClassification> classify,
        AbstractionsCanonicalTick formedTick,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new ArgumentException("World ID cannot be null or whitespace.", nameof(worldId));
        }

        if (cells == null)
        {
            throw new ArgumentNullException(nameof(cells));
        }

        if (classify == null)
        {
            throw new ArgumentNullException(nameof(classify));
        }

        var results = new List<TerrainFeature>(cells.Count);

        foreach (var cell in cells)
        {
            var classification = classify(cell);

            var feature = await GenerateTerrainFeatureAsync(
                worldId,
                cell,
                classification.Type,
                formedTick,
                classification.Elevation,
                classification.HasRiver,
                classification.IsVolcanic,
                classification.IsCoastal,
                cancellationToken).ConfigureAwait(false);

            results.Add(feature);
        }

        return results;
    }

    public Task<SpeciesEntity> GenerateSpeciesAsync(
        string worldId,
        SpeciesGenerationRequest request,
        AbstractionsCanonicalTick emergenceTick,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new System.ArgumentException("World ID cannot be null or whitespace.", nameof(worldId));
        }

        if (request is null)
        {
            throw new System.ArgumentNullException(nameof(request));
        }

        return _primordialWorldNamingService.CreateSpeciesAsync(
            worldId,
            request.Id,
            request.Type,
            emergenceTick,
            request.Characteristics,
            request.Behavior,
            request.PreferredHabitats,
            request.IsIntelligent,
            request.CanFly,
            request.IsAquatic,
            cancellationToken);
    }

    public async Task<IReadOnlyList<SpeciesEntity>> GenerateSpeciesAsync(
        string worldId,
        IReadOnlyList<SpeciesGenerationRequest> requests,
        AbstractionsCanonicalTick emergenceTick,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new System.ArgumentException("World ID cannot be null or whitespace.", nameof(worldId));
        }

        if (requests is null)
        {
            throw new System.ArgumentNullException(nameof(requests));
        }

        var results = new List<SpeciesEntity>(requests.Count);

        foreach (var request in requests)
        {
            var species = await GenerateSpeciesAsync(
                worldId,
                request,
                emergenceTick,
                cancellationToken).ConfigureAwait(false);

            results.Add(species);
        }

        return results;
    }
}
