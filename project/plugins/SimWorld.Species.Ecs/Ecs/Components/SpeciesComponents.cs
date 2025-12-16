namespace SimWorld.Species.Ecs.Components;

public readonly record struct SpeciesPopulation(string SpeciesId, long Population);

public readonly record struct CarryingCapacity(long Capacity);

public readonly record struct MigrationIntent(string TargetRegionId, float Probability);

public readonly record struct TrophicLevel(int Level);

public readonly record struct NicheRequirements(float MinTemp, float MaxTemp, float MinMoisture);

public readonly record struct FoodWebEdge(string PreySpeciesId, float ConsumptionRate);

public readonly record struct SpeciesViability(long MinViablePopulation, int GenerationsSinceFounding);

public readonly record struct IsolationStatus(long IsolatedSince, float GeneticDrift);
