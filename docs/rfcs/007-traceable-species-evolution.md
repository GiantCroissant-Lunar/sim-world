# RFC-007: Traceable Species Evolution

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Depends On: RFC-001, RFC-002, RFC-005

---

## 1. Overview

This RFC defines the **Traceable Species Evolution** system for Sim-World. It realizes the "Spore-like" vision of procedural biology, but with a **permanent, verifiable fossil record** stored in the Hash Chain.

Key concepts:

- **Species** are immutable snapshots of a genome at a point in time.
- **Evolution** is a branching tree of `Speciation` events.
- **Genomes** are data structures defining traits, not just random seeds.

---

## 2. Species Layer

### 2.1 Species Entity

A Species represents a distinct biological population with a shared genome.

> **Immutable Snapshot Semantics**: A species' **identity** is the immutable tuple of `(ParentSpeciesId, Genome.DnaHash, FormedTick)`. This identity never changes. However, the species **document** contains mutable tracking fields (`Status`, `ExtinctTick`, `FossilRecord`) that are updated via events. Think of it as: the "what it is" is immutable, but "what happened to it" is tracked separately.
>
> For gameplay, use `SpeciesPopulation` (regional population data). For lore/history queries, use `Species` + events + `FossilRecord`.

#### Data Model (ArangoDB `species` collection)

````csharp
public record Species
{
    public required string Id { get; init; }           // "species_slime_001"
    public required string Name { get; init; }         // "Proto-Slime"
    public required string ParentSpeciesId { get; init; } // null for genesis species

    // Biology
    public required Genome Genome { get; init; }
    public required TrophicLevel TrophicLevel { get; init; } // Producer, Herbivore, Carnivore
    public required List<string> BiomeAdaptations { get; init; } // ["Aquatic", "Tropical"]

    // Status
    public required SpeciesStatus Status { get; init; } // Extant, Extinct, Fossilized
    public required CanonicalTick FormedTick { get; init; }
    public required CanonicalTick? ExtinctTick { get; init; }

    // Fossil record (for extinct species)
    /// <summary>
    /// Tick range when fossils from this species can be found.
    /// Helps with archaeological/paleontological queries.
    /// </summary>
    public required FossilRange? FossilRecord { get; init; }
}

public enum SpeciesStatus { Extant, Endangered, Extinct, Fossilized }

/// <summary>
/// Fossil record information for extinct species.
/// </summary>
public record FossilRange
{
    public required CanonicalTick EarliestFossil { get; init; }  // First appearance in fossil record
    public required CanonicalTick LatestFossil { get; init; }    // Last appearance
    public required List<string> FossilSiteRegionIds { get; init; }  // Where fossils are found
    public required float PreservationQuality { get; init; }     // 0.0 to 1.0 (how complete)
}

---

### 2.3 Species Population

Species have regional populations that can be tracked:

```csharp
/// <summary>
/// Population of a species in a specific region at a point in time.
/// </summary>
public record SpeciesPopulation
{
    public required string SpeciesId { get; init; }
    public required string RegionId { get; init; }
    public required long Population { get; init; }     // Estimated count
    public required CanonicalTick Tick { get; init; }  // When this was recorded
    public required float GrowthRate { get; init; }    // Annual growth rate
    public required float CarryingCapacity { get; init; } // Max for this region
}
````

### 2.2 Genome Structure

The Genome is the "source code" of the species, structured as a **stable gene dictionary** for proper diff tracking:

```csharp
public record Genome
{
    /// <summary>
    /// Named gene dictionary for stable diffing.
    /// Keys are gene names, values are gene data.
    /// This enables: random mutation, environmental pressure, domestication, parallel evolution.
    /// </summary>
    public required Dictionary<string, GeneValue> Genes { get; init; }

    // Genetic Hash (for quick comparison)
    public string DnaHash => ComputeHash();

    private string ComputeHash()
    {
        var sorted = Genes.OrderBy(g => g.Key);
        var json = JsonSerializer.Serialize(sorted);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)))[..16];
    }
}

/// <summary>
/// A single gene value with type information.
/// </summary>
public record GeneValue
{
    public required string Type { get; init; }   // "float", "int", "enum", "string"
    public required object Value { get; init; }  // The actual value
    public required string? Unit { get; init; }  // Optional unit ("meters", "kg")
}

// Example genome:
// {
//   "Genes": {
//     "size": { "Type": "float", "Value": 2.5, "Unit": "meters" },
//     "limbs": { "Type": "int", "Value": 4, "Unit": null },
//     "skinType": { "Type": "enum", "Value": "Scales", "Unit": null },
//     "metabolism": { "Type": "float", "Value": 0.7, "Unit": null },
//     "aggression": { "Type": "float", "Value": 0.3, "Unit": null },
//     "biomeAdaptation": { "Type": "string", "Value": "Tropical", "Unit": null }
//   }
// }

/// <summary>
/// Compute diff between two genomes as a dictionary of changes.
/// </summary>
public static Dictionary<string, GeneDiff> ComputeGenomeDiff(Genome parent, Genome child)
{
    var diff = new Dictionary<string, GeneDiff>();

    foreach (var (gene, childValue) in child.Genes)
    {
        if (!parent.Genes.TryGetValue(gene, out var parentValue))
        {
            diff[gene] = new GeneDiff(null, childValue.Value, "Added");
        }
        else if (!parentValue.Value.Equals(childValue.Value))
        {
            diff[gene] = new GeneDiff(parentValue.Value, childValue.Value, "Changed");
        }
    }

    foreach (var gene in parent.Genes.Keys.Except(child.Genes.Keys))
    {
        diff[gene] = new GeneDiff(parent.Genes[gene].Value, null, "Removed");
    }

    return diff;
}

public record GeneDiff(object? OldValue, object? NewValue, string ChangeType);
```

---

## 3. Evolutionary Events

### 3.1 Speciation

Occurs when a population diverges enough to form a new species (e.g., due to isolation or adaptive radiation).

#### Event: `Speciation`

```json
{
  "eventType": "Speciation",
  "tick": 5000000,
  "domainLayer": "Species",
  "entityType": "Species",
  "entityId": "species_land_walker_001",
  "payload": {
    "parentSpeciesId": "species_fish_001",
    "mechanism": "Allopatric", // Geographic isolation
    "mutationSummary": "Limbs developed, Lungs developed",
    "genomeDiff": {
      "limbs": { "oldValue": 0, "newValue": 4, "changeType": "Changed" },
      "biomeAdaptation": {
        "oldValue": "Ocean",
        "newValue": "Coast",
        "changeType": "Changed"
      },
      "lungCapacity": {
        "oldValue": null,
        "newValue": 0.5,
        "changeType": "Added"
      }
    }
  },
  "causalEventId": "evt_uplift_001" // Mountain range caused isolation
}
```

### 3.2 Population Events

#### Event: `PopulationShift`

Occurs when species population changes significantly in a region.

```json
{
  "eventType": "PopulationShift",
  "tick": 6000000,
  "domainLayer": "Species",
  "entityType": "Species",
  "entityId": "species_megaslime_001",
  "payload": {
    "regionId": "region_swamp_001",
    "oldPopulation": 50000,
    "newPopulation": 12000,
    "cause": "PredatorInvasion",
    "percentChange": -76
  }
}
```

#### Event: `Bottleneck`

Occurs when a species population crashes to near-extinction levels.

```json
{
  "eventType": "Bottleneck",
  "tick": 7000000,
  "domainLayer": "Species",
  "entityType": "Species",
  "entityId": "species_great_elk_001",
  "payload": {
    "survivingPopulation": 200,
    "previousPopulation": 50000,
    "cause": "IceAge",
    "geneticDiversityLoss": 0.85,
    "affectedRegions": ["region_northern_plains", "region_tundra"]
  }
}
```

### 3.3 Extinction

Occurs when a species fails to adapt or is wiped out.

#### Event: `Extinction`

```json
{
  "eventType": "Extinction",
  "tick": 65000000,
  "domainLayer": "Species",
  "entityType": "Species",
  "entityId": "species_dino_rex",
  "payload": {
    "cause": "MassExtinctionEvent", // Linked to Meteor/IceAge
    "lastPopulation": 0,
    "lifespanTicks": 20000000
  },
  "causalEventId": "evt_meteor_impact_001"
}
```

---

## 4. Graph Relationships (ArangoDB)

### 4.1 The Tree of Life

The core structure is the `evolves_from` edge.

```aql
// Get full ancestry of a species
FOR v, e, p IN 1..100 OUTBOUND "species/human_001" evolves_from
  RETURN v.name
// Result: ["Hominid", "Primate", "Mammal", "Synapsid", "Tetrapod", "Fish", "Slime"]
```

### 4.2 Ecological Web

Edges representing interactions:

- `eats`: Species -> Species (Food Web)
- `inhabits`: Species -> Region (Distribution)
- `competes_with`: Species -> Species

---

## 5. Integration with Other Layers

### 5.1 Geology & Climate (RFC-005)

- **Biomes**: Species have `BiomeAdaptations`. If the climate changes (e.g., Forest -> Desert), species must adapt (Speciation) or die (Extinction).
- **Isolation**: Plate tectonics (Uplift, Drift) split populations, driving Allopatric Speciation.

### 5.2 Culture (RFC-006)

- **Domestication**: Cultures can domesticate species. This creates a new "Domesticated" subspecies (e.g., Wolf → Dog). See §5.4 below.
- **Hunting**: Over-hunting by a Culture can cause Extinction events.

### 5.4 Domestication Event

Domestication is a first-class event connecting Species and Culture layers:

```json
{
  "eventType": "Domestication",
  "tick": 8500000,
  "domainLayer": "Species",
  "entityType": "Species",
  "entityId": "species_domestic_dog_001",
  "causalEventId": "evt_culture_settle_001",
  "payload": {
    "wildAncestorId": "species_gray_wolf_001",
    "domesticatedSpeciesId": "species_domestic_dog_001",
    "domesticatingCultureId": "culture_river_people_001",
    "domesticationPurpose": "Hunting",
    "genomeDiff": {
      "changedGenes": ["tameness", "size", "coat_color"],
      "oldValues": { "tameness": 0.1, "size": 0.9 },
      "newValues": { "tameness": 0.9, "size": 0.7 }
    },
    "regionId": "region_world001_1.3.5"
  }
}
```

This enables queries like:

- "Which cultures domesticated which species?"
- "What was the wild ancestor of this domestic animal?"
- "How did domestication change the genome?"

### 5.3 Primordial (RFC-004)

- **True Names**: Every species has a Primordial name generated at creation (e.g., _Gôr-thûl_ = "Great Hunter"). Cultural names (e.g., "Lion") are derived from this.

---

## 6. Event Type Summary

For quick reference, here are the species-related event types:

| Event Type        | Description                                            |
| ----------------- | ------------------------------------------------------ |
| `Speciation`      | New species branches from parent (includes genomeDiff) |
| `PopulationShift` | Significant population change in a region              |
| `Bottleneck`      | Near-extinction population crash                       |
| `Extinction`      | Species dies out completely                            |
| `Migration`       | Species moves to new region                            |
| `Hybridization`   | Two species interbreed to form hybrid                  |
| `Domestication`   | Species domesticated by a culture (creates subspecies) |

> **Note**: For the authoritative list of all event types, see RFC-001 Appendix B.

---

## 7. Summary

RFC-007 completes the biological pillar of the Traceable World. It allows us to simulate not just a static ecosystem, but a **dynamic, evolving history of life**. Every creature in the world has a story—a lineage that can be traced back to the primordial slime, recorded forever in the Hash Chain.
