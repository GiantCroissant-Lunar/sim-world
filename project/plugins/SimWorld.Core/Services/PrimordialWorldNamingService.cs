using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Primordial;
using SimWorld.Spatial.Abstractions;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;
using SpaceTerrainType = SimWorld.Spatial.Abstractions.TerrainType;
using SpeciesEntity = SimWorld.Species.Abstractions.Species;
using SpeciesCharacteristics = SimWorld.Species.Abstractions.SpeciesCharacteristics;
using SpeciesBehavior = SimWorld.Species.Abstractions.SpeciesBehavior;
using SpeciesClassification = SimWorld.Species.Abstractions.SpeciesClassification;

namespace SimWorld.Core.Services;

public sealed class PrimordialWorldNamingService
{
    private readonly IPrimordialFieldNamingService _namingService;

    public PrimordialWorldNamingService(IPrimordialFieldNamingService namingService)
    {
        _namingService = namingService ?? throw new ArgumentNullException(nameof(namingService));
    }

    public async Task<TerrainFeature> CreateTerrainFeatureAsync(
        string worldId,
        string id,
        SpaceTerrainType type,
        AbstractionsCanonicalTick formedTick,
        Point2D<CanonicalLength> position,
        CanonicalLength elevation,
        bool hasRiver,
        bool isVolcanic,
        bool isCoastal,
        CanonicalArea? area = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new ArgumentException("World ID cannot be null or whitespace.", nameof(worldId));
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Terrain feature ID cannot be null or whitespace.", nameof(id));
        }

        var field = MapTerrainToSemanticField(type);

        var modifiers = new List<string>();

        if (elevation > new CanonicalLength(3.0))
        {
            modifiers.Add("high");
        }
        else if (elevation < new CanonicalLength(0.0))
        {
            modifiers.Add("low");
        }

        if (hasRiver)
        {
            modifiers.Add("water");
        }

        if (isVolcanic)
        {
            modifiers.Add("fire");
        }

        var nameResult = await _namingService
            .ComposeCanonicalPrimordialNameAsync(worldId, field, modifiers, cancellationToken)
            .ConfigureAwait(false);

        return new TerrainFeature
        {
            Id = id,
            Type = type,
            FormedTick = formedTick,
            Position = position,
            Elevation = elevation,
            PrimordialName = nameResult.TrueForm,
            CulturalNames = new Dictionary<string, string>(),
            Meaning = nameResult.Meaning,
            Area = area
        };
    }

    public async Task<SpeciesEntity> CreateSpeciesAsync(
        string worldId,
        string id,
        SpeciesType type,
        AbstractionsCanonicalTick emergenceTick,
        SpeciesCharacteristics characteristics,
        SpeciesBehavior behavior,
        IReadOnlyList<string> preferredHabitats,
        bool isIntelligent,
        bool canFly,
        bool isAquatic,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new ArgumentException("World ID cannot be null or whitespace.", nameof(worldId));
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Species ID cannot be null or whitespace.", nameof(id));
        }

        if (preferredHabitats is null)
        {
            throw new ArgumentNullException(nameof(preferredHabitats));
        }

        var field = MapSpeciesTypeToSemanticField(type);

        var modifiers = new List<string>();

        if (isIntelligent)
        {
            modifiers.Add("wise");
        }

        if (canFly)
        {
            modifiers.Add("sky");
        }

        if (isAquatic)
        {
            modifiers.Add("water");
        }

        var nameResult = await _namingService
            .ComposeCanonicalPrimordialNameAsync(worldId, field, modifiers, cancellationToken)
            .ConfigureAwait(false);

        return new SpeciesEntity
        {
            Id = id,
            EmergenceTick = emergenceTick,
            PrimordialName = nameResult.TrueForm,
            CulturalNames = new Dictionary<string, string>(),
            Characteristics = characteristics,
            Behavior = behavior,
            PreferredHabitats = new List<string>(preferredHabitats),
            IsIntelligent = isIntelligent,
            Meaning = nameResult.Meaning
        };
    }

    private static SemanticField MapTerrainToSemanticField(SpaceTerrainType terrainType)
    {
        return terrainType switch
        {
            SpaceTerrainType.Mountain => SemanticField.Mountain,
            SpaceTerrainType.Volcano => SemanticField.Volcano,
            SpaceTerrainType.River => SemanticField.River,
            SpaceTerrainType.Lake => SemanticField.Lake,
            SpaceTerrainType.Forest => SemanticField.Forest,
            SpaceTerrainType.Desert => SemanticField.Desert,
            SpaceTerrainType.Plain => SemanticField.Plain,
            SpaceTerrainType.Swamp => SemanticField.Swamp,
            SpaceTerrainType.Glacier => SemanticField.Glacier,
            SpaceTerrainType.Canyon => SemanticField.Canyon,
            SpaceTerrainType.Coastline => SemanticField.Coast,
            SpaceTerrainType.Island => SemanticField.Island,
            SpaceTerrainType.Valley => SemanticField.Valley,
            SpaceTerrainType.Hill => SemanticField.Hill,
            _ => SemanticField.Terrain
        };
    }

    private static SemanticField MapSpeciesTypeToSemanticField(SpeciesType speciesType)
    {
        return speciesType switch
        {
            SpeciesType.Mammal => SemanticField.Mammal,
            SpeciesType.Bird => SemanticField.Bird,
            SpeciesType.Reptile => SemanticField.Reptile,
            SpeciesType.Fish => SemanticField.Fish,
            SpeciesType.Insect => SemanticField.Insect,
            SpeciesType.Plant => SemanticField.Plant_Species,
            SpeciesType.Magical => SemanticField.Magical,
            SpeciesType.Elemental => SemanticField.Elemental,
            _ => SemanticField.Species
        };
    }
}
