namespace SimWorld.Ecs.Components.Eco;

/// <summary>
/// Population of a species in a region.
/// </summary>
/// <param name="SpeciesId">Species identifier.</param>
/// <param name="Population">Current population count.</param>
public readonly record struct SpeciesPopulation(string SpeciesId, long Population);

/// <summary>
/// Carrying capacity for a species in a region.
/// </summary>
/// <param name="Capacity">Maximum sustainable population.</param>
public readonly record struct CarryingCapacity(long Capacity);

/// <summary>
/// Intent to migrate to another region.
/// </summary>
/// <param name="TargetRegionId">Target region identifier.</param>
/// <param name="Probability">Probability of migration (0-1).</param>
public readonly record struct MigrationIntent(string TargetRegionId, float Probability);

/// <summary>
/// Trophic level in the food web.
/// </summary>
/// <param name="Level">Trophic level (1=producer, 2+=consumers).</param>
public readonly record struct TrophicLevel(int Level);

/// <summary>
/// Niche requirements for a species.
/// </summary>
/// <param name="MinTemp">Minimum tolerable temperature in Celsius.</param>
/// <param name="MaxTemp">Maximum tolerable temperature in Celsius.</param>
/// <param name="MinMoisture">Minimum required moisture (0-1).</param>
public readonly record struct NicheRequirements(float MinTemp, float MaxTemp, float MinMoisture);

/// <summary>
/// Food web relationship between predator and prey.
/// </summary>
/// <param name="PreySpeciesId">Species identifier of the prey.</param>
/// <param name="ConsumptionRate">Rate of consumption per predator per tick.</param>
public readonly record struct FoodWebEdge(string PreySpeciesId, float ConsumptionRate);

/// <summary>
/// Species viability status.
/// </summary>
/// <param name="MinViablePopulation">Minimum viable population for the species.</param>
/// <param name="GenerationsSinceFounding">Number of generations since founding.</param>
public readonly record struct SpeciesViability(long MinViablePopulation, int GenerationsSinceFounding);

/// <summary>
/// Isolation status for speciation detection.
/// </summary>
/// <param name="IsolatedSince">Tick when isolation started.</param>
/// <param name="GeneticDrift">Accumulated genetic drift factor.</param>
public readonly record struct IsolationStatus(long IsolatedSince, float GeneticDrift);
