# Supporting Libraries

**Reference for supporting library projects that assist sim-world development.**

## Overview

Sim-world leverages several supporting library projects located in the parent `plate-projects` directory. These libraries provide specialized functionality for plugin architecture, shared utilities, procedural generation, spatial algorithms, text generation, and entity component systems.

**IMPORTANT**: When implementing features that require functionality provided by these libraries, agents should:

1. **Check if a supporting library exists** - Don't reinvent the wheel
2. **Use the library's abstractions** - Follow its patterns and conventions
3. **Contribute improvements upstream** - If you find bugs or need features, consider contributing back
4. **Reference project paths** - These are local projects, not NuGet packages (during development)

## Supporting Library Projects

### 1. modern-satsuma

**Location**: `D:\lunar-snake\personal-work\plate-projects\modern-satsuma`

**Purpose**: Graph algorithms and data structures

**Use Cases in Sim-World**:

- Graph traversal algorithms (ancestry trees, etymology chains)
- Pathfinding and connectivity analysis
- Network flow algorithms for resource/influence modeling
- Cycle detection in evolutionary relationships

**When to Use**:

- Implementing complex graph algorithms beyond basic AQL traversals
- Client-side graph analysis when ArangoDB queries are not suitable
- Validation of graph structures (e.g., ensuring DAG properties)

**Integration Notes**:

- May complement ArangoDB for in-memory graph operations
- Useful for algorithms not easily expressed in AQL
- Consider performance trade-offs vs. database queries

---

### 2. pcg-rng-port

**Location**: `D:\lunar-snake\personal-work\plate-projects\pcg-rng-port`

**Purpose**: PCG (Permuted Congruential Generator) random number generation

**Use Cases in Sim-World**:

- **Deterministic procedural generation** - Critical for replay and verification
- Seeded random generation for world features
- Reproducible random events in event sourcing
- Hash-based seeding from causal chains

**When to Use**:

- ANY procedural generation that must be reproducible
- Random event generation that must be verifiable from event history
- Seeding from world parameters or event IDs
- Multi-stream RNG for parallel generation

**Integration Notes**:

- **CRITICAL**: Use PCG for all random generation, not `System.Random`
- Seed from event chain context for reproducibility
- Document seed sources in event metadata
- Consider using event hash as seed for deterministic outcomes

**Example**:

```csharp
// ✅ GOOD: Deterministic, reproducible from event
var rng = new PcgRandom(seedFromEventHash);
var outcome = GenerateRandomOutcome(rng);

// ❌ BAD: Non-deterministic, breaks replay
var rng = new Random();
var outcome = GenerateRandomOutcome(rng);
```

---

### 3. spade-port

**Location**: `D:\lunar-snake\personal-work\plate-projects\spade-port`

**Purpose**: Spatial data structures and algorithms (Delaunay triangulation, Voronoi diagrams)

**Use Cases in Sim-World**:

- Terrain generation and mesh subdivision
- Spatial partitioning for geographic features
- Region boundary generation (political borders, climate zones)
- Neighborhood analysis for spatial relationships

**When to Use**:

- Generating terrain meshes or height fields
- Computing spatial relationships between geographic entities
- Partitioning world space into regions
- Analyzing proximity and connectivity of spatial features

**Integration Notes**:

- Complements geographic coordinate systems
- May integrate with rendering/visualization later
- Consider canonical space units (see CanonicalLength, CanonicalArea)

---

### 4. tracery-port

**Location**: `D:\lunar-snake\personal-work\plate-projects\tracery-port`

**Purpose**: Tracery text generation (grammar-based procedural text)

**Use Cases in Sim-World**:

- **Narrative event descriptions** - Generate natural language event summaries
- Procedural naming (places, characters, items)
- Cultural text generation (myths, histories, traditions)
- Dynamic flavor text and lore

**When to Use**:

- Generating human-readable event descriptions
- Creating naming grammars for world entities
- Procedural storytelling and narrative generation
- Cultural content generation (myths, legends, oral traditions)

**Integration Notes**:

- Grammar definitions can be versioned alongside world schemas
- Consider culture-specific grammars for different civilizations
- May integrate with language evolution system for authentic names
- Use seeded RNG (pcg-rng-port) for deterministic text generation

**Example Use Cases**:

- Event narration: `"In the year {year}, {ruler} of {kingdom} declared war on {enemy}"`
- Place naming: `"{terrain-prefix}{cultural-infix}{geographic-suffix}"`
- Procedural myths: Grammar templates for creation stories, hero tales, etc.

---

### 5. unify-ecs

**Location**: `D:\lunar-snake\personal-work\plate-projects\unify-ecs`

**Purpose**: Entity Component System (ECS) architecture

**Use Cases in Sim-World**:

- **World state materialization** - Efficient query and projection of event-sourced state
- High-performance simulation systems (species, climate, geology)
- Component-based entity modeling
- System-based processing of world updates

**When to Use**:

- Building projection systems for materialized world state
- Implementing high-performance simulation systems
- Managing complex entity relationships and behaviors
- Real-time or near-real-time world state queries

**Integration Notes**:

- **NOT for event storage** - ECS is for materialized/projected state only
- Events remain in event store; ECS holds current world state
- Consider ECS for read-optimized projections
- May power future real-time simulation features

**Architecture Integration**:

```
Event Store (source of truth)
    ↓ (projection)
ECS World State (materialized, queryable)
    ↓ (queries)
Visualization / API / Simulation Systems
```

**Example**:

```csharp
// ECS holds projected state
world.CreateEntity()
    .AddComponent(new Position(x, y))
    .AddComponent(new TerrainFeature(type))
    .AddComponent(new CulturalInfluence(cultureId));

// Systems process entities
terrainSystem.Update(deltaTime);
cultureSystem.Update(deltaTime);
```

---

### 6. plugin-archi

**Location**: `D:\lunar-snake\personal-work\plate-projects\plugin-archi`

**Purpose**: Plugin architecture and infrastructure

**Use Cases in Sim-World**:

- **Plugin-based extensibility** - Modular architecture for sim-world features
- Dynamic loading of simulation systems and handlers
- Dependency injection and service composition
- Plugin lifecycle management and discovery

**When to Use**:

- Implementing modular simulation systems (geology, climate, biology plugins)
- Creating extensible event handler systems
- Building pluggable domain services
- Managing cross-cutting concerns and dependencies

**Integration Notes**:

- Provides infrastructure for sim-world's plugin-based architecture
- Enables clean separation of core vs. domain-specific logic
- Supports dynamic composition of simulation features
- May power future modding/extension capabilities

**Example Use Cases**:

- Event handler plugins for different simulation domains
- Materialization projectors as plugins
- Domain-specific services (climate system, geology system, etc.)
- Custom world generation plugins

**Architecture Pattern**:

```csharp
// Define plugin interface
public interface ISimulationPlugin
{
    string Name { get; }
    void Initialize(IServiceProvider services);
    Task ProcessAsync(WorldEvent evt);
}

// Register plugins
services.AddPlugin<GeologyPlugin>();
services.AddPlugin<ClimatePlugin>();
services.AddPlugin<BiologyPlugin>();

// Runtime discovery and execution
var plugins = serviceProvider.GetServices<ISimulationPlugin>();
foreach (var plugin in plugins)
{
    await plugin.ProcessAsync(worldEvent);
}
```

---

### 7. plate-shared

**Location**: `D:\lunar-snake\personal-work\plate-projects\plate-shared`

**Purpose**: Shared utilities and common code for plate-projects

**Use Cases in Sim-World**:

- **Common utilities** - Shared helpers, extensions, and utilities
- Cross-project abstractions and interfaces
- Shared data structures and algorithms
- Common patterns and base classes

**When to Use**:

- Accessing shared utilities that are common across plate-projects
- Using standardized patterns and abstractions
- Leveraging common extension methods and helpers
- Building on shared infrastructure

**Integration Notes**:

- Foundation library for all plate-projects including sim-world
- Provides consistent patterns across the project suite
- May include common interfaces for determinism, serialization, etc.
- Keep sim-world-specific logic in sim-world; only truly shared code here

**Common Utilities May Include**:

- Extension methods for collections, strings, etc.
- Common validation utilities
- Shared serialization helpers
- Base classes for common patterns
- Shared constants and enumerations

**Best Practices**:

```csharp
// ✅ GOOD: Truly shared utility
public static class CollectionExtensions
{
    public static bool IsNullOrEmpty<T>(this IEnumerable<T> source)
        => source == null || !source.Any();
}

// ❌ BAD: Sim-world specific logic doesn't belong in plate-shared
public static class WorldEventExtensions
{
    public static bool IsSignificant(this WorldEvent evt) { ... }
}
```

**Integration Consideration**:

- Use for genuinely reusable utilities
- Don't create dependencies on sim-world-specific concepts
- Consider if utility should be in plate-shared vs. sim-world local helpers

---

## Integration Patterns

### Project References

When integrating these libraries:

```xml
<!-- In .csproj files -->
<ItemGroup>
  <ProjectReference Include="..\..\..\pcg-rng-port\PcgRandom.csproj" />
  <ProjectReference Include="..\..\..\tracery-port\Tracery.csproj" />
  <!-- etc. -->
</ItemGroup>
```

### Dependency Management

- **Local development**: Use project references (as above)
- **Future**: May publish as NuGet packages
- **Versioning**: Follow semantic versioning for breaking changes

### Common Usage Patterns

#### Deterministic Generation

```csharp
// Seed RNG from event context
var seed = HashUtility.ComputeSeed(eventId, worldId);
var rng = new PcgRandom(seed);

// Generate with Tracery
var grammar = LoadGrammar("place-names");
var placeName = grammar.Flatten("#origin#", rng);
```

#### Spatial + ECS Integration

```csharp
// Generate terrain with spade
var triangulation = DelaunayTriangulation.Create(points);

// Project into ECS for queries
foreach (var triangle in triangulation.Faces)
{
    var entity = world.CreateEntity()
        .AddComponent(new TerrainMesh(triangle))
        .AddComponent(new Elevation(heightMap[triangle.Center]));
}
```

#### Graph Analysis + ArangoDB

```csharp
// Complex analysis with modern-satsuma
var graph = BuildGraphFromArangoDB(worldId);
var stronglyConnected = graph.StronglyConnectedComponents();

// Store results back as events
foreach (var component in stronglyConnected)
{
    EmitEvent(new CulturalClusterDetectedEvent
    {
        MemberIds = component.Vertices.ToArray()
    });
}
```

---

## Development Workflow

### When Implementing New Features

1. **Check supporting libraries first**

   - Does plate-shared already have this utility or helper?
   - Does plugin-archi provide the extensibility pattern you need?
   - Does pcg-rng-port provide RNG capabilities you need?
   - Does tracery-port support the text generation pattern?
   - Does spade-port have the spatial algorithm you're implementing?
   - Does unify-ecs fit the projection/materialization needs?

2. **Evaluate library fit**

   - Does it align with sim-world's determinism requirements?
   - Is it compatible with event sourcing patterns?
   - Does it integrate cleanly with existing code?
   - For plate-shared: Is it truly reusable across projects, or sim-world specific?

3. **Contribute improvements**
   - If you find bugs, fix them in the library project
   - If you need new features, add them upstream
   - Keep sim-world and libraries loosely coupled
   - For plate-shared: Only add genuinely shared utilities

### Testing with Supporting Libraries

- **Unit tests**: Mock library interfaces where appropriate
- **Integration tests**: Test actual library integration
- **Verify determinism**: Especially for pcg-rng-port and tracery-port
- **Performance testing**: For spade-port and unify-ecs usage

---

## Quick Reference

| Library            | Primary Use             | Key Benefit                    | Sim-World Integration                            |
| ------------------ | ----------------------- | ------------------------------ | ------------------------------------------------ |
| **plugin-archi**   | Plugin infrastructure   | Modular extensibility          | Plugin-based architecture for simulation systems |
| **plate-shared**   | Shared utilities        | Common code reuse              | Foundation utilities for all plate-projects      |
| **modern-satsuma** | Graph algorithms        | Advanced graph analysis        | Complement ArangoDB queries                      |
| **pcg-rng-port**   | Random generation       | Deterministic RNG              | **CRITICAL** for all random generation           |
| **spade-port**     | Spatial algorithms      | Delaunay/Voronoi               | Terrain generation, spatial partitioning         |
| **tracery-port**   | Text generation         | Grammar-based text             | Event narration, naming, procedural lore         |
| **unify-ecs**      | Entity-component system | High-performance state queries | World state materialization/projection           |

---

## Notes for AI Agents

When working on sim-world features:

1. **✅ DO**: Check if a supporting library solves your problem
2. **✅ DO**: Use plugin-archi for modular, extensible simulation systems
3. **✅ DO**: Use plate-shared for common utilities (check there first before creating local helpers)
4. **✅ DO**: Use pcg-rng-port for ALL random generation (never System.Random)
5. **✅ DO**: Consider tracery-port for any text generation needs
6. **✅ DO**: Use spade-port for spatial/geometric algorithms
7. **✅ DO**: Consider unify-ecs for materialized state projections
8. **❌ DON'T**: Reimplement functionality that exists in supporting libraries
9. **❌ DON'T**: Use non-deterministic RNG (breaks event replay)
10. **❌ DON'T**: Store event-sourced state in ECS (ECS is for projections only)
11. **❌ DON'T**: Put sim-world-specific code in plate-shared (only truly shared utilities)

When in doubt, ask: "Is there a supporting library for this?" before implementing from scratch.
