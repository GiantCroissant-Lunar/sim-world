using System.Collections.Generic;
using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.WorldCreation;

/// <summary>
/// Pre-built world configuration presets.
/// Mirrors the existing SimWorld.Abstractions.WorldCreation.WorldPresets.
/// </summary>
public static class WorldPresets
{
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

    public static WorldCreationConfig RealEarth(string name, long seed, string demSourceId)
    {
        return new WorldCreationConfig
        {
            Name = name,
            Seed = seed,
            Scale = WorldScalePresets.EarthLike,
            PlateCount = 15,
            RealmsPerPlate = 20,
            Terrain = new TerrainConfig
            {
                TerrainSource = TerrainSourceKind.ExternalHeightfieldFixed,
                ExternalSourceId = demSourceId,
                ExternalSourceVersion = "1.0"
            },
            PrimordialLexemeCount = 500,
            InitialPhase = SimulationPhase.Cultural,
            RunGeologicalBootstrap = false
        };
    }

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
