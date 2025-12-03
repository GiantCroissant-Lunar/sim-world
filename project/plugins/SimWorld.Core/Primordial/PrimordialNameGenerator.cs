using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Space;
using SimWorld.Time;
using SpaceTerrainType = SimWorld.Abstractions.Space.TerrainType;

namespace SimWorld.Core.Primordial;

/// <summary>
/// Generates Primordial "true names" for entities and concepts.
/// Uses deterministic, seed-based generation for consistency.
/// </summary>
public class PrimordialNameGenerator : IPrimordialNameGenerator
{
    private readonly Random _random;
    private readonly Dictionary<SemanticField, List<string>> _semanticLexemes;

    public PrimordialNameGenerator(int seed = 12345)
    {
        _random = new Random(seed);
        _semanticLexemes = InitializeSemanticLexemes();
    }

    /// <summary>
    /// Generates a true name for a semantic field.
    /// </summary>
    /// <param name="field">The semantic field to generate a name for.</param>
    /// <param name="modifiers">Optional modifiers to influence the name.</param>
    /// <returns>A primordial true name.</returns>
    public string GenerateTrueName(SemanticField field, params string[] modifiers)
    {
        if (!_semanticLexemes.TryGetValue(field, out var baseLexemes) || baseLexemes.Count == 0)
        {
            return GenerateFallbackName(field);
        }

        var root = baseLexemes[_random.Next(baseLexemes.Count)];

        if (modifiers.Length == 0)
        {
            return root;
        }

        var modifierLexemes = modifiers
            .Select(m => ApplyModifier(root, m))
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .ToList();

        if (modifierLexemes.Count == 0)
        {
            return root;
        }

        var parts = new List<string> { root };
        parts.AddRange(modifierLexemes);
        return string.Join("-", parts);
    }

    /// <summary>
    /// Generate a true name for a terrain feature based on its properties.
    /// </summary>
    /// <param name="feature">The terrain feature to name.</param>
    /// <returns>A Primordial true name for the feature.</returns>
    public string GenerateTerrainName(object feature)
    {
        var terrainType = GetTerrainType(feature);
        var elevation = GetElevation(feature);
        var hasRiver = GetBooleanProperty(feature, "HasRiver");
        var isVolcanic = GetBooleanProperty(feature, "IsVolcanic");

        var semanticField = GetSemanticFieldForTerrain(terrainType);
        var modifiers = new List<string>();

        // Elevation-based modifiers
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

        return GenerateTrueName(semanticField, modifiers.ToArray());
    }

    /// <summary>
    /// Generate a true name for a species based on its traits.
    /// </summary>
    /// <param name="species">The species to name.</param>
    /// <returns>A Primordial true name for the species.</returns>
    public string GenerateSpeciesName(object species)
    {
        var speciesType = GetSpeciesType(species);
        var isSentient = GetBooleanProperty(species, "IsSentient");
        var canFly = GetBooleanProperty(species, "CanFly");
        var isAquatic = GetBooleanProperty(species, "IsAquatic");

        var semanticField = GetSemanticFieldForSpecies(speciesType);
        var modifiers = new List<string>();

        if (isSentient)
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

        return GenerateTrueName(semanticField, modifiers.ToArray());
    }

    private static Dictionary<SemanticField, List<string>> InitializeSemanticLexemes()
    {
        // Focus on the SemanticField values formalized in PrimordialLexeme.
        // Additional fields will fall back to GenerateFallbackName until
        // they are modeled in future RFCs.
        return new Dictionary<SemanticField, List<string>>
        {
            [SemanticField.Terrain] = new()
            {
                "tor", "nor", "dûm", "gond", "ereb", "tum", "rhûn", "annon"
            },
            [SemanticField.Water] = new()
            {
                "sîr", "nen", "duin", "glen", "ril", "lîn", "brannon"
            },
            [SemanticField.Earth] = new()
            {
                "amon", "tîr", "cal", "dor", "gûl", "mon", "carad"
            },
            [SemanticField.Fire] = new()
            {
                "nâr", "ur", "thang", "gath", "aig", "faug", "drû"
            },
            [SemanticField.Air] = new()
            {
                "súl", "menel", "wil", "hîr", "ael", "gwaew", "lasse"
            },
            [SemanticField.Sky] = new()
            {
                "menel", "wil", "gil", "sil", "calen", "galadh", "rûn"
            },
            [SemanticField.Life] = new()
            {
                "cuil", "guil", "sanwe", "elda", "fëa", "hröa", "aer"
            },
            [SemanticField.Plant] = new()
            {
                "las", "aeg", "neldor", "alf", "galadh", "brethil", "yavann"
            },
            [SemanticField.Animal] = new()
            {
                "huan", "roch", "cû", "lûg", "draug", "gwath", "narch"
            },
            [SemanticField.Species] = new()
            {
                "eldar", "edain", "naugrim", "periannath", "kelvar", "olvar"
            },
            [SemanticField.Mammal] = new()
            {
                "huan", "roch", "mammal", "fur", "warm-blooded"
            },
            [SemanticField.Bird] = new()
            {
                "aig", "thor", "gwing", "eagle", "hawk"
            },
            [SemanticField.Reptile] = new()
            {
                "lôke", "drûg", "serpent", "scale"
            },
            [SemanticField.Fish] = new()
            {
                "lîn", "nen", "gil", "scale", "water"
            },
            [SemanticField.Insect] = new()
            {
                "gweg", "fly", "buzz", "wing"
            },
            [SemanticField.Plant_Species] = new()
            {
                "las", "aeg", "neldor", "root", "leaf"
            },
            [SemanticField.Magical] = new()
            {
                "lûth", "gûl", "sorcery", "spell", "charm"
            },
            [SemanticField.Elemental] = new()
            {
                "fire", "water", "earth", "air", "spirit"
            },
            [SemanticField.Mountain] = new()
            {
                "tor", "amon", "ereb", "carad", "celebdil"
            },
            [SemanticField.River] = new()
            {
                "sîr", "nen", "duin", "glen", "brannon"
            },
            [SemanticField.Forest] = new()
            {
                "taur", "eryn", "nan", "lad", "brethil"
            },
            [SemanticField.Desert] = new()
            {
                "gorg", "harad", "morn", "thraw"
            },
            [SemanticField.Ocean] = new()
            {
                "gaer", "beleg", "falas", "rî", "ramma"
            },
            [SemanticField.Island] = new()
            {
                "tol", "balar", "himling", "númen"
            },
            [SemanticField.Valley] = new()
            {
                "imlad", "nan", "tumladen", "calen"
            },
            [SemanticField.Hill] = new()
            {
                "amon", "emyn", "erech"
            },
            [SemanticField.Plain] = new()
            {
                "tum", "dor", "calen"
            },
            [SemanticField.Swamp] = new()
            {
                "nindalf", "gwar", "dru", "mire"
            },
            [SemanticField.Lake] = new()
            {
                "nen", "helev", "mir", "aelin"
            },
            [SemanticField.Coast] = new()
            {
                "falas", "gaer", "rî", "ond"
            },
            [SemanticField.Volcano] = new()
            {
                "aig", "thang", "gath", "ur"
            },
            [SemanticField.Glacier] = new()
            {
                "hel", "car", "loss", "ice"
            },
            [SemanticField.Canyon] = new()
            {
                "ram", "dol", "carad", "ereb"
            },
            [SemanticField.Cave] = new()
            {
                "gond", "hollow", "under", "deep"
            }
        };
    }

    private static string ApplyModifier(string root, string modifier)
    {
        return modifier switch
        {
            "high" => root.StartsWith("k", StringComparison.OrdinalIgnoreCase)
                ? "kâr"
                : "kâr-" + root,
            "low" => root.StartsWith("d", StringComparison.OrdinalIgnoreCase)
                ? "dûm"
                : "dûm-" + root,
            "water" => root.EndsWith("n", StringComparison.OrdinalIgnoreCase)
                ? root + "en"
                : root + "-nen",
            "fire" => root.EndsWith("r", StringComparison.OrdinalIgnoreCase)
                ? root + "aig"
                : root + "-ur",
            "sky" => root.StartsWith("m", StringComparison.OrdinalIgnoreCase)
                ? "menel"
                : root + "-wil",
            "wise" => root.EndsWith("r", StringComparison.OrdinalIgnoreCase)
                ? root + "ion"
                : root + "-ion",
            "strong" => root.EndsWith("d", StringComparison.OrdinalIgnoreCase)
                ? root + "bor"
                : root + "-thang",
            _ => root
        };
    }

    private string GenerateFallbackName(SemanticField field)
    {
        var prefix = field switch
        {
            SemanticField.Terrain => "tor",
            SemanticField.Water => "nen",
            SemanticField.Fire => "ur",
            SemanticField.Species => "eld",
            _ => "unknown"
        };

        return prefix + _random.Next(100, 999);
    }

    private static SpaceTerrainType GetTerrainType(object feature)
    {
        if (feature is TerrainFeature terrainFeature)
        {
            return terrainFeature.Type;
        }

        var typeProperty = feature.GetType().GetProperty("Type");
        if (typeProperty?.GetValue(feature) is SpaceTerrainType terrainType)
        {
            return terrainType;
        }

        // Fallback to mountain if we can't determine type
        return SpaceTerrainType.Mountain;
    }

    private static CanonicalLength GetElevation(object feature)
    {
        if (feature is TerrainFeature terrainFeature)
        {
            return terrainFeature.Elevation;
        }

        var elevationProperty = feature.GetType().GetProperty("Elevation");
        if (elevationProperty?.GetValue(feature) is CanonicalLength elevation)
        {
            return elevation;
        }

        return CanonicalLength.Zero;
    }

    private static bool GetBooleanProperty(object obj, string propertyName)
    {
        var property = obj.GetType().GetProperty(propertyName);
        return property?.GetValue(obj) is bool value && value;
    }

    private static SpeciesType GetSpeciesType(object species)
    {
        var typeProperty = species.GetType().GetProperty("Type");
        if (typeProperty?.GetValue(species) is SpeciesType speciesType)
        {
            return speciesType;
        }

        return SpeciesType.Mammal; // Fallback
    }

    private static SemanticField GetSemanticFieldForTerrain(SpaceTerrainType terrainType)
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

    private static SemanticField GetSemanticFieldForSpecies(SpeciesType speciesType)
    {
        return speciesType switch
        {
            SpeciesType.Mammal => SemanticField.Mammal,
            SpeciesType.Bird => SemanticField.Bird,
            SpeciesType.Reptile => SemanticField.Reptile,
            SpeciesType.Amphibian => SemanticField.Animal,
            SpeciesType.Fish => SemanticField.Fish,
            SpeciesType.Insect => SemanticField.Insect,
            SpeciesType.Plant => SemanticField.Plant_Species,
            SpeciesType.Magical => SemanticField.Magical,
            SpeciesType.Elemental => SemanticField.Elemental,
            _ => SemanticField.Species
        };
    }

    public PrimordialLexeme GenerateLexeme(SemanticField field, Random random)
    {
        if (random is null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        var trueForm = GenerateTrueName(field);
        var id = $"prim_{field.ToString().ToLowerInvariant()}_{random.Next(1000, 1_000_000):D6}";

        return new PrimordialLexeme
        {
            Id = id,
            TrueForm = trueForm,
            Meaning = field.ToString(),
            Field = field,
            CreatedTick = 0,
            CompoundOf = null
        };
    }
}
