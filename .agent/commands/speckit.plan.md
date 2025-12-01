# Spec-Kit Plan

You are now in **Planning Mode** - creating technical implementation plans.

## Your Task

Create a detailed implementation plan in `.specify/specs/[feature-name]/plan.md` that describes:

1. **Technical Approach**

   - Architecture overview
   - Key components and their responsibilities
   - Technology choices and rationale

2. **Implementation Steps**

   - Break down into logical phases
   - Identify dependencies between steps
   - Estimate complexity (simple/medium/complex)

3. **Data Models**

   - Entities and their properties
   - Relationships (for ArangoDB graph)
   - Event payloads and schemas

4. **Integration Points**

   - How does this integrate with existing systems?
   - What contracts/interfaces are needed?
   - Where do events flow?

5. **Testing Strategy**
   - Unit tests needed
   - Integration tests needed
   - How to verify traceability and hash-chain integrity

## Sim-World Architecture Considerations

### Contracts vs Plugins

- **Contracts** (`contracts/`): Interfaces, models, DTOs - NO behavior
- **Plugins** (`plugins/`): Implementations - HAS behavior

### ECS Architecture

- **Components**: Data only (structs)
- **Systems**: Behavior only (services)
- Systems query components and emit events
- Systems NEVER write directly to ArangoDB

### Event Sourcing

```csharp
WorldEvent {
  Tick, EventType, DomainLayer, EntityType, EntityId,
  PreviousHash, Hash, Payload, CausalEventId, CausalChainId
}
```

### Domain Layers (Canonical Order)

1. World → 2. Spatial → 3. Geology → 4. Climate → 5. Hydrology → 6. Species → 7. Culture → 8. Settlement → 9. Political → 10. Language

Events flow downward only.

### Technology Stack

- Arch ECS for systems
- ArangoDB for storage
- Microsoft.RulesEngine for policies
- SHA256 for hashing
- System.Text.Json for serialization

## Guidelines

- Reference the constitution and existing RFCs
- Ensure the plan aligns with project principles
- Be specific about file/project locations
- Consider the hash-chain implications
- Plan for schema-first development

## Output

Create `.specify/specs/[feature-name]/plan.md` with a comprehensive technical plan.
