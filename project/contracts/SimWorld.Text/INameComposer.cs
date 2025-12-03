using SimWorld.Abstractions.Primordial;

namespace SimWorld.Text;

/// <summary>
/// Result of Primordial name composition.
/// </summary>
public record PrimordialNameResult
{
    /// <summary>
    /// The generated true form in Primordial.
    /// </summary>
    public required string TrueForm { get; init; }

    /// <summary>
    /// Human-readable meaning of the name.
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Primary semantic field of the name.
    /// </summary>
    public required SemanticField PrimaryField { get; init; }

    /// <summary>
    /// Component roots that make up the name.
    /// </summary>
    public required IReadOnlyList<string> Components { get; init; }

    /// <summary>
    /// The underlying Tracery expansion result.
    /// </summary>
    public required TraceryExpansionResult ExpansionResult { get; init; }
}

/// <summary>
/// Result of cultural name derivation.
/// </summary>
public record CulturalNameResult
{
    /// <summary>
    /// The surface form in the culture's language.
    /// </summary>
    public required string SurfaceForm { get; init; }

    /// <summary>
    /// The culture that created this name.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// The naming pattern used.
    /// </summary>
    public required ToponymPattern Pattern { get; init; }

    /// <summary>
    /// The base Primordial name this derives from.
    /// </summary>
    public required string BasePrimordialName { get; init; }

    /// <summary>
    /// The underlying Tracery expansion result.
    /// </summary>
    public required TraceryExpansionResult ExpansionResult { get; init; }
}

/// <summary>
/// Patterns for culture-specific toponyms.
/// </summary>
public enum ToponymPattern
{
    /// <summary>
    /// Primordial name adapted to culture's phonology.
    /// </summary>
    Direct,

    /// <summary>
    /// "River {baseName}", "{baseName} River"
    /// </summary>
    River,

    /// <summary>
    /// "Mount {baseName}", "{baseName} Peak"
    /// </summary>
    Mount,

    /// <summary>
    /// "Fort {baseName}", "{baseName}hold"
    /// </summary>
    Fort,

    /// <summary>
    /// "New {baseName}"
    /// </summary>
    New,

    /// <summary>
    /// "Great {baseName}"
    /// </summary>
    Great,

    /// <summary>
    /// "Little {baseName}"
    /// </summary>
    Little,

    /// <summary>
    /// "Old {baseName}"
    /// </summary>
    Old,

    /// <summary>
    /// "Port {baseName}", "{baseName}haven"
    /// </summary>
    Port,

    /// <summary>
    /// "Holy {baseName}", "Blessed {baseName}"
    /// </summary>
    Sacred,

    /// <summary>
    /// Culture-specific pattern from grammar.
    /// </summary>
    Custom
}

/// <summary>
/// Context for terrain feature naming.
/// </summary>
public record TerrainNameContext
{
    /// <summary>
    /// Type of terrain feature.
    /// </summary>
    public required TerrainType Type { get; init; }

    /// <summary>
    /// Elevation of the feature.
    /// </summary>
    public required double Elevation { get; init; }

    /// <summary>
    /// Whether the feature has a river.
    /// </summary>
    public required bool HasRiver { get; init; }

    /// <summary>
    /// Whether the feature is volcanic.
    /// </summary>
    public required bool IsVolcanic { get; init; }

    /// <summary>
    /// Whether the feature is coastal.
    /// </summary>
    public required bool IsCoastal { get; init; }

    /// <summary>
    /// Additional properties for custom naming logic.
    /// </summary>
    public IReadOnlyDictionary<string, object>? AdditionalProperties { get; init; }
}

/// <summary>
/// Context for species naming.
/// </summary>
public record SpeciesNameContext
{
    /// <summary>
    /// Primary habitat of the species.
    /// </summary>
    public required string Habitat { get; init; }

    /// <summary>
    /// Diet type of the species.
    /// </summary>
    public required string Diet { get; init; }

    /// <summary>
    /// Relative size of the species.
    /// </summary>
    public required double Size { get; init; }

    /// <summary>
    /// Distinctive traits for naming.
    /// </summary>
    public required IReadOnlyList<string> DistinctiveTraits { get; init; }
}

/// <summary>
/// Terrain types for naming context.
/// </summary>
public enum TerrainType
{
    /// <summary>Mountain terrain.</summary>
    Mountain,
    /// <summary>Hill terrain.</summary>
    Hill,
    /// <summary>Valley terrain.</summary>
    Valley,
    /// <summary>River terrain.</summary>
    River,
    /// <summary>Lake terrain.</summary>
    Lake,
    /// <summary>Ocean terrain.</summary>
    Ocean,
    /// <summary>Plain terrain.</summary>
    Plain,
    /// <summary>Forest terrain.</summary>
    Forest,
    /// <summary>Desert terrain.</summary>
    Desert,
    /// <summary>Swamp terrain.</summary>
    Swamp,
    /// <summary>Glacier terrain.</summary>
    Glacier,
    /// <summary>Volcano terrain.</summary>
    Volcano,
    /// <summary>Island terrain.</summary>
    Island,
    /// <summary>Peninsula terrain.</summary>
    Peninsula,
    /// <summary>Bay terrain.</summary>
    Bay,
    /// <summary>Canyon terrain.</summary>
    Canyon
}

/// <summary>
/// Composes Primordial true names using grammar-based patterns.
/// Integrates with RFC-004 PrimordialNameGenerator.
/// </summary>
public interface INameComposer
{
    /// <summary>
    /// Generate a Primordial true name for a semantic concept.
    /// </summary>
    /// <param name="field">The semantic field of the concept.</param>
    /// <param name="modifiers">Modifiers to refine the concept.</param>
    /// <param name="seed">Deterministic seed for reproducibility.</param>
    /// <returns>The generated Primordial name and metadata.</returns>
    PrimordialNameResult ComposePrimordialName(
        SemanticField field,
        IReadOnlyList<string> modifiers,
        TracerySeed seed);

    /// <summary>
    /// Generate a terrain feature name based on properties.
    /// </summary>
    /// <param name="context">The terrain feature context.</param>
    /// <param name="seed">Deterministic seed for reproducibility.</param>
    /// <returns>The generated Primordial name and metadata.</returns>
    PrimordialNameResult ComposeTerrainName(
        TerrainNameContext context,
        TracerySeed seed);

    /// <summary>
    /// Generate a species true name based on traits.
    /// </summary>
    /// <param name="context">The species context.</param>
    /// <param name="seed">Deterministic seed for reproducibility.</param>
    /// <returns>The generated Primordial name and metadata.</returns>
    PrimordialNameResult ComposeSpeciesName(
        SpeciesNameContext context,
        TracerySeed seed);

    /// <summary>
    /// Generate a culture-specific toponym from a Primordial name.
    /// </summary>
    /// <param name="primordialName">The base Primordial name.</param>
    /// <param name="cultureId">The culture generating the name.</param>
    /// <param name="pattern">The naming pattern to use.</param>
    /// <param name="seed">Deterministic seed for reproducibility.</param>
    /// <returns>The generated cultural name and metadata.</returns>
    CulturalNameResult ComposeCulturalName(
        string primordialName,
        string cultureId,
        ToponymPattern pattern,
        TracerySeed seed);
}
