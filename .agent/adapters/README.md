# Sim-World Adapters

External service integrations for sim-world.

## Overview

Adapters provide integration with external services and APIs. Sim-world inherits most adapters from the parent pigeon-pea project but may define simulation-specific adapters.

## Parent Adapters

Sim-world uses all parent adapters from `../../../.agent/adapters/`:

- **GitHub API** - Repository interactions, PR management
- **Claude API** - AI assistance
- **Other platform adapters** - As defined in parent

## Sim-World Specific Adapters

Currently, no sim-world-specific adapters are defined. Future adapters may include:

### ArangoDB Adapter (Planned)

**Purpose**: Graph database operations for evolutionary relationships.

**Responsibilities**:
- Document CRUD operations
- Edge creation and traversal
- AQL query execution
- Transaction management
- Index management

**See**: [graph-modeling.md](../rules/graph-modeling.md) for patterns

### Event Store Adapter (Planned)

**Purpose**: Event sourcing and hash chain management.

**Responsibilities**:
- Event appending with hash chain validation
- Event replay for projections
- Snapshot management
- Hash chain verification

**See**: [event-sourcing.md](../rules/event-sourcing.md) for patterns

### External Visualization Tools (Future)

**Purpose**: Integration with world visualization tools.

**Potential integrations**:
- Fantasy Map Generator (for terrain visualization)
- Custom species evolution tree visualizer
- Language family tree generator
- Timeline visualization tools

## Creating New Adapters

When sim-world needs a new adapter:

1. **Define interface** in `SimWorld.Abstractions`
2. **Implement adapter** in appropriate plugin
3. **Document here** with purpose and usage
4. **Add to DI** in service configuration
5. **Write tests** for adapter behavior

## Adapter Patterns

### Example: ArangoDB Adapter

```csharp
// Interface
public interface IGraphDatabase
{
    Task<T?> GetDocument<T>(string collection, string key);
    Task InsertDocument<T>(string collection, T document);
    Task InsertEdge(string collection, object edge);
    Task<IEnumerable<T>> QueryAsync<T>(string aql, object bindVars);
}

// Implementation
public class ArangoDbAdapter : IGraphDatabase
{
    private readonly IArangoContext _context;
    
    public async Task<T?> GetDocument<T>(string collection, string key)
    {
        // Implementation
    }
    
    // ... other methods
}

// Registration
services.AddSingleton<IGraphDatabase, ArangoDbAdapter>();
```

## See Also

- **[Parent Adapters](../../../../.agent/adapters/)** - Inherited adapters
- **[Rules](../rules/)** - Integration patterns
- **[Commands](../commands/)** - Commands using adapters
