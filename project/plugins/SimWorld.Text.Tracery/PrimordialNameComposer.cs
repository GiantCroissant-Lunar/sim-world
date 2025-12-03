// <copyright file="PrimordialNameComposer.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace SimWorld.Text.Tracery;

using SimWorld.Abstractions.Primordial;
using TerrainType = SimWorld.Text.TerrainType;

/// <summary>
/// Composes Primordial true names using Tracery grammar-based patterns.
/// </summary>
/// <remarks>
/// Integrates with RFC-004's IPrimordialNameGenerator to provide grammar-based
/// name generation while maintaining determinism and traceability.
/// </remarks>
public sealed class PrimordialNameComposer : INameComposer
{
    private readonly ITraceryEngine _engine;
    private readonly IGrammarRegistry _registry;

    /// <summary>
    /// Initializes a new instance of the <see cref="PrimordialNameComposer"/> class.
    /// </summary>
    /// <param name="engine">The Tracery engine for grammar expansion.</param>
    /// <param name="registry">The grammar registry containing name grammars.</param>
    public PrimordialNameComposer(ITraceryEngine engine, IGrammarRegistry registry)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    /// <inheritdoc/>
    public PrimordialNameResult ComposePrimordialName(
        SemanticField field,
        IReadOnlyList<string> modifiers,
        TracerySeed seed)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        ArgumentNullException.ThrowIfNull(seed);

        var symbols = new Dictionary<string, string>
        {
            ["semantic_field"] = field.ToString().ToLowerInvariant(),
        };

        // Add modifiers as symbols
        for (var i = 0; i < modifiers.Count; i++)
        {
            symbols[$"modifier_{i}"] = modifiers[i];
        }

        symbols["modifier_count"] = modifiers.Count.ToString();

        // Select the rule based on semantic field
        var ruleName = GetRuleForField(field);
        var result = _engine.ExpandRule("primordial", ruleName, seed, symbols);

        return new PrimordialNameResult
        {
            TrueForm = result.Text,
            Meaning = BuildMeaning(field, modifiers),
            PrimaryField = field,
            Components = ExtractComponents(result),
            ExpansionResult = result,
        };
    }

    /// <inheritdoc/>
    public PrimordialNameResult ComposeTerrainName(
        TerrainNameContext context,
        TracerySeed seed)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(seed);

        var symbols = new Dictionary<string, string>
        {
            ["terrain_type"] = context.Type.ToString().ToLowerInvariant(),
            ["elevation"] = context.Elevation.ToString("F0"),
            ["has_river"] = context.HasRiver.ToString().ToLowerInvariant(),
            ["is_volcanic"] = context.IsVolcanic.ToString().ToLowerInvariant(),
            ["is_coastal"] = context.IsCoastal.ToString().ToLowerInvariant(),
        };

        var ruleName = GetTerrainRule(context.Type);
        var result = _engine.ExpandRule("primordial", ruleName, seed, symbols);

        var field = MapTerrainToSemanticField(context.Type);

        return new PrimordialNameResult
        {
            TrueForm = result.Text,
            Meaning = $"{context.Type} feature",
            PrimaryField = field,
            Components = ExtractComponents(result),
            ExpansionResult = result,
        };
    }

    /// <inheritdoc/>
    public PrimordialNameResult ComposeSpeciesName(
        SpeciesNameContext context,
        TracerySeed seed)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(seed);

        var symbols = new Dictionary<string, string>
        {
            ["habitat"] = context.Habitat,
            ["diet"] = context.Diet,
            ["size"] = context.Size.ToString("F1"),
        };

        for (var i = 0; i < context.DistinctiveTraits.Count; i++)
        {
            symbols[$"trait_{i}"] = context.DistinctiveTraits[i];
        }

        symbols["trait_count"] = context.DistinctiveTraits.Count.ToString();

        var ruleName = GetSpeciesRule(context.Habitat);
        var result = _engine.ExpandRule("primordial", ruleName, seed, symbols);

        return new PrimordialNameResult
        {
            TrueForm = result.Text,
            Meaning = $"{context.Diet} {context.Habitat}-dweller",
            PrimaryField = SemanticField.Animal,
            Components = ExtractComponents(result),
            ExpansionResult = result,
        };
    }

    /// <inheritdoc/>
    public CulturalNameResult ComposeCulturalName(
        string primordialName,
        string cultureId,
        ToponymPattern pattern,
        TracerySeed seed)
    {
        ArgumentNullException.ThrowIfNull(primordialName);
        ArgumentNullException.ThrowIfNull(cultureId);
        ArgumentNullException.ThrowIfNull(seed);

        var symbols = new Dictionary<string, string>
        {
            ["base_name"] = primordialName,
            ["culture_id"] = cultureId,
            ["pattern"] = pattern.ToString().ToLowerInvariant(),
        };

        // Try culture-specific grammar first
        var grammarId = $"culture/{cultureId}/toponyms";
        if (!_engine.HasGrammar(grammarId))
        {
            grammarId = "culture/default/toponyms";
        }

        var ruleName = GetToponymRule(pattern);
        var result = _engine.ExpandRule(grammarId, ruleName, seed, symbols);

        // If the grammar doesn't exist or the rule doesn't exist, apply pattern directly
        if (!result.IsSuccess)
        {
            var surfaceForm = ApplyPatternDirect(primordialName, pattern);
            result = new TraceryExpansionResult
            {
                Text = surfaceForm,
                GrammarId = "_direct_",
                GrammarVersion = 1,
                Seed = seed,
            };
        }

        return new CulturalNameResult
        {
            SurfaceForm = result.Text,
            CultureId = cultureId,
            Pattern = pattern,
            BasePrimordialName = primordialName,
            ExpansionResult = result,
        };
    }

    private static string GetRuleForField(SemanticField field)
    {
        return field switch
        {
            SemanticField.Water => "truename_water",
            SemanticField.Fire => "truename_fire",
            SemanticField.Earth => "truename_earth",
            SemanticField.Air => "truename_air",
            SemanticField.Mountain => "truename_mountain",
            SemanticField.Animal => "species_name",
            SemanticField.Plant => "species_plant",
            _ => "truename",
        };
    }

    private static string GetTerrainRule(TerrainType type)
    {
        return type switch
        {
            TerrainType.Mountain => "terrain_mountain",
            TerrainType.Hill => "terrain_hill",
            TerrainType.Valley => "terrain_valley",
            TerrainType.River => "terrain_river",
            TerrainType.Lake => "terrain_lake",
            TerrainType.Ocean => "terrain_coastline",
            TerrainType.Plain => "terrain_plain",
            TerrainType.Forest => "terrain_forest",
            TerrainType.Desert => "terrain_desert",
            TerrainType.Swamp => "terrain_swamp",
            TerrainType.Glacier => "terrain_glacier",
            TerrainType.Volcano => "terrain_volcano",
            TerrainType.Island => "terrain_island",
            TerrainType.Peninsula => "terrain_coastline",
            TerrainType.Bay => "terrain_coastline",
            TerrainType.Canyon => "terrain_canyon",
            _ => "terrain_name",
        };
    }

    private static string GetSpeciesRule(string habitat)
    {
        return habitat.ToLowerInvariant() switch
        {
            "aquatic" or "ocean" or "lake" or "river" => "species_fish",
            "aerial" or "sky" => "species_bird",
            "underground" or "cave" => "species_mammal",
            "forest" or "jungle" => "species_mammal",
            "desert" or "arid" => "species_reptile",
            _ => "species_name",
        };
    }

    private static string GetToponymRule(ToponymPattern pattern)
    {
        return pattern switch
        {
            ToponymPattern.Direct => "toponym_direct",
            ToponymPattern.River => "toponym_river",
            ToponymPattern.Mount => "toponym_mount",
            ToponymPattern.Fort => "toponym_fort",
            ToponymPattern.New => "toponym_new",
            ToponymPattern.Great => "toponym_great",
            ToponymPattern.Little => "toponym_little",
            ToponymPattern.Old => "toponym_old",
            ToponymPattern.Port => "toponym_port",
            ToponymPattern.Sacred => "toponym_sacred",
            ToponymPattern.Custom => "toponym_custom",
            _ => "toponym_direct",
        };
    }

    private static string ApplyPatternDirect(string baseName, ToponymPattern pattern)
    {
        return pattern switch
        {
            ToponymPattern.Direct => baseName,
            ToponymPattern.River => $"{baseName} River",
            ToponymPattern.Mount => $"Mount {baseName}",
            ToponymPattern.Fort => $"Fort {baseName}",
            ToponymPattern.New => $"New {baseName}",
            ToponymPattern.Great => $"Great {baseName}",
            ToponymPattern.Little => $"Little {baseName}",
            ToponymPattern.Old => $"Old {baseName}",
            ToponymPattern.Port => $"Port {baseName}",
            ToponymPattern.Sacred => $"Holy {baseName}",
            _ => baseName,
        };
    }

    private static SemanticField MapTerrainToSemanticField(TerrainType type)
    {
        return type switch
        {
            TerrainType.Mountain or TerrainType.Hill or TerrainType.Canyon => SemanticField.Mountain,
            TerrainType.River or TerrainType.Lake or TerrainType.Ocean or TerrainType.Bay => SemanticField.Water,
            TerrainType.Volcano => SemanticField.Fire,
            TerrainType.Glacier => SemanticField.Cold,
            TerrainType.Plain or TerrainType.Valley => SemanticField.Earth,
            TerrainType.Forest or TerrainType.Swamp => SemanticField.Plant,
            TerrainType.Desert => SemanticField.Earth,
            TerrainType.Island or TerrainType.Peninsula => SemanticField.Water,
            _ => SemanticField.Earth,
        };
    }

    private static string BuildMeaning(SemanticField field, IReadOnlyList<string> modifiers)
    {
        var modifierString = modifiers.Count > 0 ? string.Join(" ", modifiers) + " " : string.Empty;
        return $"{modifierString}{field.ToString().ToLowerInvariant()} concept";
    }

    private static IReadOnlyList<string> ExtractComponents(TraceryExpansionResult result)
    {
        // Extract unique symbols that were expanded
        if (result.ExpansionTrace == null)
        {
            return [];
        }

        return result.ExpansionTrace
            .Select(t => t.Split(' ')[0])
            .Where(s => !s.StartsWith("origin", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList()
            .AsReadOnly();
    }
}
