namespace SimWorld.Ecs.Components.SocioCultural;

/// <summary>
/// Culture entity reference.
/// </summary>
/// <param name="CultureId">Culture identifier.</param>
public readonly record struct CultureRef(string CultureId);

/// <summary>
/// State (political entity) reference.
/// </summary>
/// <param name="StateId">State identifier.</param>
/// <param name="GovernmentType">Type of government.</param>
public readonly record struct StateRef(string StateId, string GovernmentType);

/// <summary>
/// Settlement with population.
/// </summary>
/// <param name="SettlementId">Settlement identifier.</param>
/// <param name="Population">Current population.</param>
public readonly record struct SettlementRef(string SettlementId, long Population);

/// <summary>
/// Cultural trait with strength.
/// </summary>
/// <param name="TraitId">Trait identifier.</param>
/// <param name="Strength">Trait strength (0-1).</param>
public readonly record struct CultureTraitRef(string TraitId, float Strength);

/// <summary>
/// Active war/conflict.
/// </summary>
/// <param name="WarId">War identifier.</param>
/// <param name="AggressorId">Aggressor state identifier.</param>
/// <param name="DefenderId">Defender state identifier.</param>
public readonly record struct WarRef(string WarId, string AggressorId, string DefenderId);

/// <summary>
/// Trade route between settlements.
/// </summary>
/// <param name="PartnerId">Partner settlement identifier.</param>
/// <param name="Volume">Trade volume.</param>
public readonly record struct TradeRouteRef(string PartnerId, float Volume);

/// <summary>
/// Language reference.
/// </summary>
/// <param name="LanguageId">Language identifier.</param>
public readonly record struct LanguageRef(string LanguageId);

/// <summary>
/// Linguistic pressure from contact with another language.
/// </summary>
/// <param name="ContactLanguageId">Contact language identifier.</param>
/// <param name="Intensity">Pressure intensity (0-1).</param>
public readonly record struct LinguisticPressure(string ContactLanguageId, float Intensity);

/// <summary>
/// Resource stress indicator.
/// </summary>
/// <param name="FoodStress">Food availability stress (0-1, higher = more stress).</param>
/// <param name="WaterStress">Water availability stress (0-1).</param>
public readonly record struct ResourceStress(float FoodStress, float WaterStress);

/// <summary>
/// Diplomatic relation between states.
/// </summary>
/// <param name="OtherStateId">Other state identifier.</param>
/// <param name="RelationType">Type of diplomatic relation.</param>
/// <param name="Strength">Relation strength (-1 to 1).</param>
public readonly record struct DiplomaticRelation(string OtherStateId, string RelationType, float Strength);
