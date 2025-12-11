namespace SimWorld.Climate.Abstractions;

/// <summary>
/// Köppen climate classification system.
/// Categorizes climates based on annual and monthly temperatures and precipitation.
/// </summary>
/// <remarks>
/// Main groups:
/// - A = Tropical climates
/// - B = Arid (dry) climates
/// - C = Temperate climates
/// - D = Continental climates
/// - E = Polar climates
/// </remarks>
public enum KoppenClassification
{
    // Tropical climates (A)
    /// <summary>Tropical rainforest climate</summary>
    Af,
    /// <summary>Tropical monsoon climate</summary>
    Am,
    /// <summary>Tropical wet and dry or savanna climate</summary>
    Aw,

    // Arid climates (B)
    /// <summary>Hot desert climate</summary>
    BWh,
    /// <summary>Cold desert climate</summary>
    BWk,
    /// <summary>Hot semi-arid (steppe) climate</summary>
    BSh,
    /// <summary>Cold semi-arid (steppe) climate</summary>
    BSk,

    // Temperate climates (C)
    /// <summary>Hot-summer Mediterranean climate</summary>
    Csa,
    /// <summary>Warm-summer Mediterranean climate</summary>
    Csb,
    /// <summary>Humid subtropical climate</summary>
    Cfa,
    /// <summary>Oceanic climate</summary>
    Cfb,

    // Continental climates (D)
    /// <summary>Hot-summer humid continental climate</summary>
    Dfa,
    /// <summary>Warm-summer humid continental climate</summary>
    Dfb,
    /// <summary>Subarctic climate</summary>
    Dfc,

    // Polar climates (E)
    /// <summary>Tundra climate</summary>
    ET,
    /// <summary>Ice cap climate</summary>
    EF
}
