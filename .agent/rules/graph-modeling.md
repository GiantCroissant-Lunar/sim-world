# Graph Modeling Rules

**Guidelines for ArangoDB graph patterns in sim-world.**

## Overview

Sim-world uses **ArangoDB** as its primary database to leverage graph capabilities for:

- **Evolutionary trees** - Species ancestry, language families
- **Etymology chains** - Word derivations across languages
- **Causal graphs** - Event causality tracking
- **Spatial relationships** - Region boundaries, settlement networks

## Quick Reference

### Golden Rules

1. **THINK IN GRAPHS** - Model relationships as first-class entities
2. **USE EDGE COLLECTIONS** - Don't store relationships in documents
3. **QUERY WITH AQL** - Use ArangoDB's graph traversal features
4. **INDEX STRATEGICALLY** - Add indexes for common traversal patterns
5. **DOCUMENT CAUSALITY** - Every edge should track why it exists

---

## Core Concepts

### Documents vs Edges

**Document Collections** (entities):

```
worlds/              - World root documents
events/              - WorldEvent documents (hash-chained)
species/             - Species nodes
languages/           - Language nodes
lexemes/             - Abstract word meanings
orthforms/           - Latin-style written forms
glyphs/              - CJK-style character symbols
cultures/            - Culture nodes
settlements/         - Settlement nodes
regions/             - Geographic regions
states/              - Political entities
```

**Edge Collections** (relationships):

```
evolves_from/        - Species → species, language → language
derived_from/        - Lexeme → lexeme (etymology)
written_as/          - Lexeme → orthform/glyph
triggered_by/        - Event → event (causality)
belongs_to/          - Settlement → culture, culture → state
borders/             - Region → region, state → state
trade_route/         - Settlement → settlement
```

---

## Collection Design Patterns

### Pattern: Evolutionary Ancestry

```javascript
// Document: species/slime_001
{
  "_key": "slime_001",
  "name": "Protoslime",
  "genome": { ... },
  "fitness": 0.75
}

// Document: species/megaslime_001
{
  "_key": "megaslime_001", 
  "name": "Megaslime",
  "genome": { ... },
  "fitness": 0.85
}

// Edge: evolves_from/123
{
  "_from": "species/megaslime_001",
  "_to": "species/slime_001",
  "speciationEventId": "evt_456",
  "tick": 10000,
  "speciationType": "allopatric"
}
```

**Query ancestry**:

```aql
// Get all ancestors of Megaslime
FOR ancestor IN 1..10 OUTBOUND 'species/megaslime_001' evolves_from
  RETURN ancestor
```

### Pattern: Etymology Chain

```javascript
// Document: lexemes/water_proto
{
  "_key": "water_proto",
  "concept": "water",
  "protoForm": "*akwa"
}

// Document: lexemes/water_classical
{
  "_key": "water_classical",
  "concept": "water",
  "form": "aqua"
}

// Edge: derived_from/789
{
  "_from": "lexemes/water_classical",
  "_to": "lexemes/water_proto",
  "soundChangeEventId": "evt_101",
  "ruleApplied": "*kw > qu / _",
  "tick": 5000
}
```

**Query etymology**:

```aql
// Get full etymology chain for a word
FOR ancestor, edge IN 1..20 OUTBOUND 'lexemes/water_modern' derived_from
  RETURN {
    form: ancestor.protoForm || ancestor.form,
    rule: edge.ruleApplied,
    tick: edge.tick
  }
```

### Pattern: Event Causality

```javascript
// Edge: triggered_by/causality_chain
{
  "_from": "events/migration_evt",
  "_to": "events/drought_evt",
  "causalChainId": "chain_drought_cascade_001",
  "description": "Migration triggered by drought"
}
```

**Query ripple effects**:

```aql
// Get all downstream effects of an event
FOR effect IN 1..5 INBOUND 'events/drought_evt' triggered_by
  RETURN effect
```

### Pattern: Multi-Script Writing Systems

```javascript
// Document: lexemes/dragon_concept
{
  "_key": "dragon_concept",
  "concept": "dragon",
  "semanticDomain": "mythology"
}

// Document: orthforms/dragon_latin
{
  "_key": "dragon_latin",
  "script": "latin",
  "text": "drakon"
}

// Document: glyphs/dragon_cjk
{
  "_key": "dragon_glyph_001",
  "script": "symbolic",
  "components": ["reptile_radical", "power_radical"],
  "meaning": "dragon"
}

// Edges: written_as
{
  "_from": "lexemes/dragon_concept",
  "_to": "orthforms/dragon_latin",
  "language": "proto_elvish",
  "tick": 1000
}

{
  "_from": "lexemes/dragon_concept",
  "_to": "glyphs/dragon_glyph_001",
  "language": "ancient_dwarven",
  "tick": 1500
}
```

**Query all forms of a concept**:

```aql
FOR form IN 1..1 OUTBOUND 'lexemes/dragon_concept' written_as
  RETURN form
```

---

## AQL Query Patterns

### Basic Traversal

```aql
// Traverse outbound (ancestors)
FOR vertex IN 1..10 OUTBOUND @startVertex evolves_from
  RETURN vertex

// Traverse inbound (descendants)
FOR vertex IN 1..10 INBOUND @startVertex evolves_from
  RETURN vertex

// Traverse any direction
FOR vertex IN 1..10 ANY @startVertex evolves_from
  RETURN vertex
```

### With Edge Data

```aql
// Include edge properties in results
FOR vertex, edge, path IN 1..20 OUTBOUND @lexeme derived_from
  RETURN {
    form: vertex.form,
    rule: edge.ruleApplied,
    event: edge.soundChangeEventId,
    pathLength: LENGTH(path.vertices)
  }
```

### Filtering During Traversal

```aql
// Find ancestors that meet criteria
FOR ancestor IN 1..10 OUTBOUND @species evolves_from
  FILTER ancestor.fitness > 0.8
  RETURN ancestor

// Filter by edge properties
FOR ancestor, edge IN 1..10 OUTBOUND @species evolves_from
  FILTER edge.tick < 5000
  RETURN ancestor
```

### Multi-Hop Patterns

```aql
// Find common ancestor of two species
LET ancestors1 = (
  FOR a IN 1..20 OUTBOUND @species1 evolves_from
    RETURN a._key
)
LET ancestors2 = (
  FOR a IN 1..20 OUTBOUND @species2 evolves_from
    RETURN a._key
)
RETURN INTERSECTION(ancestors1, ancestors2)
```

### Graph Statistics

```aql
// Count descendants
FOR species IN species
  LET descendantCount = LENGTH(
    FOR d IN 1..10 INBOUND species._id evolves_from
      RETURN 1
  )
  RETURN {
    species: species.name,
    descendants: descendantCount
  }
```

---

## Indexing Strategy

### Document Indexes

```javascript
// Create hash index for lookups
db.species.ensureIndex({
  type: "hash",
  fields: ["name"]
});

// Create skiplist for range queries
db.events.ensureIndex({
  type: "skiplist", 
  fields: ["tick"]
});

// Composite index
db.events.ensureIndex({
  type: "skiplist",
  fields: ["worldId", "tick"]
});
```

### Edge Indexes

```javascript
// Edge indexes for traversal performance
db.evolves_from.ensureIndex({
  type: "skiplist",
  fields: ["_from"]
});

db.evolves_from.ensureIndex({
  type: "skiplist",
  fields: ["_to"]
});

// Index edge properties for filtering
db.evolves_from.ensureIndex({
  type: "skiplist",
  fields: ["tick"]
});
```

---

## Integration with Events

### Creating Graph Entities from Events

```csharp
public async Task HandleSpeciationEvent(WorldEvent evt)
{
    var payload = DeserializePayload<SpeciationPayload>(evt);
    
    // Create new species document
    var newSpecies = new Species
    {
        Id = payload.NewSpeciesId,
        Name = payload.Name,
        Genome = payload.Genome
    };
    
    await _graphDb.InsertDocument("species", newSpecies);
    
    // Create edge to parent
    var edge = new EvolvesFromEdge
    {
        From = $"species/{payload.NewSpeciesId}",
        To = $"species/{payload.ParentSpeciesId}",
        SpeciationEventId = evt.Id,
        Tick = evt.Tick,
        SpeciationType = payload.Type
    };
    
    await _graphDb.InsertEdge("evolves_from", edge);
}
```

### Querying Graph for Event Context

```csharp
// Before emitting sound shift event, check etymology
public async Task<IEnumerable<string>> GetAffectedLexemes(
    string lexemeId,
    string rulePattern)
{
    const string query = @"
        FOR lexeme IN 1..5 INBOUND @lexemeId derived_from
          FILTER REGEX_TEST(lexeme.form, @rulePattern)
          RETURN lexeme._key
    ";
    
    var result = await _graphDb.QueryAsync<string>(query, new
    {
        lexemeId = $"lexemes/{lexemeId}",
        rulePattern = ConvertToRegex(rulePattern)
    });
    
    return result;
}
```

---

## State Materialization

### Projecting Graph State from Events

```csharp
public async Task<Species> MaterializeSpecies(string speciesId, long? upToTick = null)
{
    // Get all events affecting this species
    var events = await _eventRepository.GetEventsAsync(
        entityType: "Species",
        entityId: speciesId,
        upToTick: upToTick
    );
    
    // Build species state by replaying events
    var species = new Species { Id = speciesId };
    
    foreach (var evt in events.OrderBy(e => e.Tick))
    {
        species = await _eventHandlers[evt.EventType].Apply(species, evt);
    }
    
    // Verify graph consistency
    var graphSpecies = await _graphDb.GetDocument<Species>("species", speciesId);
    if (graphSpecies != null)
    {
        ValidateConsistency(species, graphSpecies);
    }
    
    return species;
}
```

---

## Common Graph Patterns

### Pattern: Sibling Species

```aql
// Find sibling species (share common parent)
FOR parent IN 1..1 OUTBOUND @species evolves_from
  FOR sibling IN 1..1 INBOUND parent evolves_from
    FILTER sibling._key != @species._key
    RETURN sibling
```

### Pattern: Language Family Tree

```aql
// Build language family tree
FOR lang IN languages
  FILTER lang.isProtoLanguage == true
  LET descendants = (
    FOR d, e, p IN 1..10 INBOUND lang._id evolves_from
      RETURN {
        language: d.name,
        depth: LENGTH(p.vertices) - 1,
        splitEvent: e.splitEventId
      }
  )
  RETURN {
    protoLanguage: lang.name,
    family: descendants
  }
```

### Pattern: Trade Network Analysis

```aql
// Find trade hubs (settlements with most connections)
FOR settlement IN settlements
  LET connections = LENGTH(
    FOR partner IN 1..1 ANY settlement._id trade_route
      RETURN 1
  )
  FILTER connections > 0
  SORT connections DESC
  LIMIT 10
  RETURN {
    settlement: settlement.name,
    connections: connections
  }
```

---

## Best Practices

### 1. Edge Direction Consistency

**Always use consistent direction for relationship types:**

- `evolves_from`: child → parent (query ancestors with OUTBOUND)
- `derived_from`: modern → ancient (query etymology with OUTBOUND)
- `borders`: region → neighbor (use ANY for bidirectional)

### 2. Document Lifecycle

**Don't delete documents, mark as inactive:**

```javascript
{
  "_key": "extinct_species_001",
  "name": "Dodo",
  "extinct": true,
  "extinctionTick": 15000,
  "extinctionEventId": "evt_999"
}
```

### 3. Edge Properties

**Always include context in edges:**

```javascript
{
  "_from": "species/b",
  "_to": "species/a",
  "speciationEventId": "evt_123",  // ✅ Link to event
  "tick": 10000,                     // ✅ When it happened
  "speciationType": "allopatric"     // ✅ How it happened
}
```

### 4. Query Performance

**Limit traversal depth:**

```aql
// ✅ Good - bounded depth
FOR ancestor IN 1..10 OUTBOUND @species evolves_from
  RETURN ancestor

// ❌ Bad - unbounded depth
FOR ancestor IN OUTBOUND @species evolves_from
  RETURN ancestor
```

---

## Resources

- **[RFC-001](../../docs/rfcs/001-sim-world-architecture.md)** - Graph storage architecture
- **[RFC-003](../../docs/rfcs/003-multi-script-language-evolution.md)** - Language graph patterns
- **[event-sourcing.md](event-sourcing.md)** - Event integration
- **[ArangoDB Manual](https://www.arangodb.com/docs/)** - Official documentation
