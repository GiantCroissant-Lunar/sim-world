using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;

namespace SimWorld.Language.Primordial;

/// <summary>
/// A word in the Primordial Language - the "true name" of a concept.
/// Stored in ArangoDB primordial_lexemes collection.
/// </summary>
public record PrimordialLexeme
{
    /// <summary>
    /// Unique identifier for the primordial lexeme.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The true phonological form in Primordial.
    /// This is the "root" from which all cultural words derive.
    /// Example: "lîn" (with diacritics for long vowels).
    /// </summary>
    public required string TrueForm { get; init; }

    /// <summary>
    /// Semantic meaning (English gloss for our reference).
    /// Example: "flowing water, river".
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Semantic field for categorization.
    /// </summary>
    public required SemanticField Field { get; init; }

    /// <summary>
    /// Tick when this concept was "named" (usually 0 for core vocabulary).
    /// Using long instead of CanonicalTick to avoid circular dependency.
    /// </summary>
    public required long CreatedTick { get; init; }

    /// <summary>
    /// If this is a compound, lists component primordial lexeme IDs.
    /// Example: "kâr-lîn" (high-water) = ["prim_high_001", "prim_water_001"]
    /// </summary>
    public IReadOnlyList<string>? CompoundOf { get; init; }
}

/// <summary>
/// Semantic fields for categorizing Primordial concepts.
/// </summary>
public enum SemanticField
{
    /// <summary>
    /// Water-related concepts (rivers, oceans, rain).
    /// </summary>
    Water,

    /// <summary>
    /// Earth-related concepts (mountains, stone, soil).
    /// </summary>
    Earth,

    /// <summary>
    /// Fire-related concepts (volcanoes, heat, light).
    /// </summary>
    Fire,

    /// <summary>
    /// Air-related concepts (wind, sky, clouds).
    /// </summary>
    Air,

    /// <summary>
    /// Plant-related concepts (trees, flowers, forests).
    /// </summary>
    Plant,

    /// <summary>
    /// Animal-related concepts (beasts, birds, fish).
    /// </summary>
    Animal,

    /// <summary>
    /// Time-related concepts (dawn, dusk, seasons).
    /// </summary>
    Time,

    /// <summary>
    /// Space-related concepts (directions, distance, location).
    /// </summary>
    Space,

    /// <summary>
    /// Quality concepts (good, evil, beauty, strength).
    /// </summary>
    Quality,

    /// <summary>
    /// Action concepts (to give, to take, to create).
    /// </summary>
    Action,

    /// <summary>
    /// Being concepts (person, spirit, god).
    /// </summary>
    Being,

    /// <summary>
    /// Sky-related concepts (celestial, heavens, cosmos).
    /// </summary>
    Sky,

    /// <summary>
    /// Life-related concepts (living, growth, vitality).
    /// </summary>
    Life,

    /// <summary>
    /// Motion-related concepts (movement, flow, change).
    /// </summary>
    Motion,

    /// <summary>
    /// Quantity concepts (number, amount, measurement).
    /// </summary>
    Quantity,

    /// <summary>
    /// Relation concepts (between, connection, relationship).
    /// </summary>
    Relation,

    /// <summary>
    /// Place concepts (location, site, position).
    /// </summary>
    Place,

    /// <summary>
    /// Tool concepts (instrument, implement, device).
    /// </summary>
    Tool,

    Terrain,
    Light,
    Dark,
    Stone,
    Wood,
    Metal,
    Ground,
    Mountain,
    River,
    Forest,
    Desert,
    Ocean,
    Island,
    Valley,
    Hill,
    Plain,
    Swamp,
    Lake,
    Coast,
    Volcano,
    Glacier,
    Canyon,
    Cave,
    Species,
    Mammal,
    Bird,
    Reptile,
    Fish,
    Insect,
    Plant_Species,
    Magical,
    Elemental,
    Humanoid,
    Elf,
    Dwarf,
    Halfling,
    Orc,
    Troll,
    Dragon,
    Wolf,
    Bear,
    Eagle,
    Horse,
    Tree,
    Flower,
    Herb,
    Mushroom,
    Berry,
    Root,
    Bark,
    Leaf,
    Seed,
    Branch,
    Trunk,
    Pollen,
    Nectar,
    Resin,
    Carnivore,
    Herbivore,
    Omnivore,
    Scavenger,
    Pack,
    Herd,
    Solitary,
    Pair,
    Territorial,
    Migratory,
    Nocturnal,
    Diurnal,
    Crepuscular,
    Swimming,
    Flying,
    Climbing,
    Burrowing,
    Jumping,
    Running,
    Prowling,
    Slithering,
    Hopping,
    Floating,
    Diving,
    Gliding,
    Fluttering,
    Soaring,
    Perching,
    Nesting,
    Denning,
    Hibernating,
    Molting,
    Camouflaging,
    Mimicking,
    Bioluminescent,
    Poisonous,
    Venomous,
    Sharp,
    Blunt,
    Fast,
    Slow,
    Strong,
    Weak,
    Large,
    Small,
    Heavy,
    Hot,
    Cold,
    Wet,
    Dry,
    Hard,
    Soft,
    Rough,
    Smooth,
    Shiny,
    Dull,
    Colorful,
    Monochrome,
    Transparent,
    Opaque,
    Reflective,
    Absorbent,
    Elastic,
    Rigid,
    Flexible,
    Brittle,
    Durable,
    Temporary,
    Permanent,
    Ancient,
    New,
    Young,
    Mature,
    Old,
    Dying,
    Dead,
    Reborn,
    Growing,
    Decaying,
    Blooming,
    Wilting,
    Ripening,
    Rotten,
    Fresh,
    Stale,
    Preserved,
    Frozen,
    Melting,
    Evaporating,
    Condensing,
    Crystallizing,
    Dissolving,
    Combining,
    Separating,
    Mixing,
    Purifying,
    Corrupting,
    Healing,
    Wounding,
    Killing,
    Creating,
    Destroying,
    Building,
    Collapsing,
    Rising,
    Falling,
    Expanding,
    Contracting,
    Spiraling,
    Linear,
    Circular,
    Chaotic,
    Ordered,
    Random,
    Deterministic,
    Probabilistic,
    Certain,
    Uncertain,
    Known,
    Unknown,
    Hidden,
    Revealed,
    Secret,
    Public,
    Private,
    Sacred,
    Profane,
    Blessed,
    Cursed,
    Lucky,
    Unlucky,
    Fortunate,
    Unfortunate,
    Joyful,
    Sorrowful,
    Angry,
    Calm,
    Fearful,
    Brave,
    Cowardly,
    Honest,
    Dishonest,
    Loyal,
    Betraying,
    Generous,
    Greedy,
    Kind,
    Cruel,
    Just,
    Unjust,
    Wise,
    Foolish,
    Patient,
    Impatient,
    Humble,
    Proud,
    Modest,
    Boastful,
    Quiet,
    Loud,
    Gentle,
    Harsh,
    Warm,
    Cool,
    Bright,
    Dim,
    Clear,
    Cloudy,
    Focused,
    Distracted,
    Determined,
    Indecisive,
    Confident,
    Insecure,
    Bold,
    Timid,
    Noble,
    Base,
    Selfless,
    Selfish,
    Altruistic,
    Egotistic,
    Arrogant,
    Devout,
    Heretical,
    Pious,
    Irreligious
}
