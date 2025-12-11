using System.Collections.Generic;
using SimWorld.Geology.Abstractions;
using SimWorld.Abstractions.Space;

namespace SimWorld.Abstractions.WorldCreation;

/// <summary>
/// Pre-built world configuration presets.
/// </summary>
public static class WorldPresets
{
    /// <summary>
    /// Earth-like world with procedural terrain.
    /// </summary>
    public static WorldCreationConfig EarthLike(string name, long seed)
    {
        return new WorldCreationConfig
        {
            Name = name,
            Seed = seed,
            Scale = WorldScalePresets.EarthLike,
            PlateCount = 8,
            RealmsPerPlate = 12,
            Terrain = new TerrainConfig
            {
                TerrainSource = TerrainSourceKind.ProceduralTectonics
            },
            PrimordialLexemeCount = 500,
            InitialPhase = SimulationPhase.Geological,
            RunGeologicalBootstrap = true,
            GeologicalBootstrapTicks = 1000
        };
    }

    /// <summary>
    /// Small fantasy world for quick testing.
    /// </summary>
    public static WorldCreationConfig SmallFantasy(string name, long seed)
    {
        return new WorldCreationConfig
        {
            Name = name,
            Seed = seed,
            Scale = WorldScalePresets.SmallWorld,
            PlateCount = 4,
            RealmsPerPlate = 5,
            Terrain = new TerrainConfig
            {
                TerrainSource = TerrainSourceKind.ProceduralTectonics
            },
            PrimordialLexemeCount = 200,
            InitialPhase = SimulationPhase.Geological,
            RunGeologicalBootstrap = true,
            GeologicalBootstrapTicks = 100
        };
    }

    /// <summary>
    /// Real Earth terrain from DEM.
    /// </summary>
    public static WorldCreationConfig RealEarth(string name, long seed, string demSourceId)
    {
        return new WorldCreationConfig
        {
            Name = name,
            Seed = seed,
            Scale = WorldScalePresets.EarthLike,
            PlateCount = 15, // Earth-like plate count
            RealmsPerPlate = 20,
            Terrain = new TerrainConfig
            {
                TerrainSource = TerrainSourceKind.ExternalHeightfieldFixed,
                ExternalSourceId = demSourceId,
                ExternalSourceVersion = "1.0"
            },
            PrimordialLexemeCount = 500,
            InitialPhase = SimulationPhase.Cultural, // Skip geology
            RunGeologicalBootstrap = false
        };
    }

    /// <summary>
    /// Paleo-Earth with terrain keyframes.
    /// </summary>
    public static WorldCreationConfig PaleoEarth(
        string name,
        long seed,
        List<TerrainKeyframe> keyframes)
    {
        return new WorldCreationConfig
        {
            Name = name,
            Seed = seed,
            Scale = WorldScalePresets.EarthLike,
            PlateCount = 8,
            RealmsPerPlate = 15,
            Terrain = new TerrainConfig
            {
                TerrainSource = TerrainSourceKind.ExternalKeyframed,
                Keyframes = keyframes,
                ExtrapolationMode = TerrainExtrapolationMode.FreeTectonics
            },
            PrimordialLexemeCount = 500,
            InitialPhase = SimulationPhase.Geological,
            RunGeologicalBootstrap = true,
            GeologicalBootstrapTicks = 500
        };
    }
}
