using System;
using System.Collections.Generic;
using SimWorld.Abstractions.Space;

namespace SimWorld.Abstractions.Primordial;

/// <summary>
/// Interface for generating Primordial true names.
/// </summary>
public interface IPrimordialNameGenerator
{
    /// <summary>
    /// Generate a Primordial true name for a concept.
    /// </summary>
    /// <param name="field">The semantic field of the concept.</param>
    /// <param name="modifiers">Optional modifiers to refine the concept.</param>
    /// <returns>A Primordial true name.</returns>
    string GenerateTrueName(SemanticField field, params string[] modifiers);

    /// <summary>
    /// Generate a true name for a terrain feature based on its properties.
    /// </summary>
    /// <param name="feature">The terrain feature to name.</param>
    /// <returns>A Primordial true name for the feature.</returns>
    string GenerateTerrainName(object feature);

    /// <summary>
    /// Generate a true name for a species based on its traits.
    /// </summary>
    /// <param name="species">The species to name.</param>
    /// <returns>A Primordial true name for the species.</returns>
    string GenerateSpeciesName(object species);

    PrimordialLexeme GenerateLexeme(SemanticField field, Random random);
}

/// <summary>
/// Represents a terrain feature for naming purposes.
/// </summary>
public interface ITerrainFeature
{
    /// <summary>
    /// Type of terrain feature.
    /// </summary>
    TerrainType Type { get; }

    /// <summary>
    /// Elevation of the feature in canonical units.
    /// </summary>
    CanonicalLength Elevation { get; }

    /// <summary>
    /// Whether the feature has a river.
    /// </summary>
    bool HasRiver { get; }

    /// <summary>
    /// Whether the feature is volcanic.
    /// </summary>
    bool IsVolcanic { get; }

    /// <summary>
    /// Position of the feature.
    /// </summary>
    CanonicalPoint Position { get; }
}

/// <summary>
/// Represents a species for naming purposes.
/// </summary>
public interface ISpecies
{
    /// <summary>
    /// Type of species.
    /// </summary>
    SpeciesType Type { get; }

    /// <summary>
    /// Whether the species is sentient.
    /// </summary>
    bool IsSentient { get; }

    /// <summary>
    /// Whether the species can fly.
    /// </summary>
    bool CanFly { get; }

    /// <summary>
    /// Whether the species lives in water.
    /// </summary>
    bool IsAquatic { get; }
}

/// <summary>
/// Types of terrain features.
/// </summary>
public enum TerrainType
{
    Mountain,
    Hill,
    Valley,
    River,
    Lake,
    Forest,
    Desert,
    Plain,
    Coast,
    Island
}

/// <summary>
/// Types of species.
/// </summary>
public enum SpeciesType
{
    Mammal,
    Bird,
    Reptile,
    Amphibian,
    Fish,
    Insect,
    Plant,
    Magical,
    Elemental
}
