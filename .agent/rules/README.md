# Sim-World Rules

Agent rules specific to sim-world development. These rules build on parent project rules and add simulation-specific guidance.

## Core Rules

### Required Reading (Priority Order)

1. **[event-sourcing.md](event-sourcing.md)** - CRITICAL: Event-first design, hash chains, causality
2. **[schema-management.md](schema-management.md)** - JSON Schema + QuickType workflow
3. **[graph-modeling.md](graph-modeling.md)** - ArangoDB patterns for evolutionary relationships
4. **[domain-modeling.md](domain-modeling.md)** - DDD patterns for event-sourced systems

### Parent Rules (Always Apply)

All rules from `../../../.agent/rules/` apply:

- **Git & Commits**: Follow conventional commits, semantic versioning
- **Code Quality**: Testing, linting, documentation standards
- **.NET Architecture**: Project structure, dependency management
- **Documentation**: RFC process, ADR usage, API docs

## Rule Categories

### Event Sourcing

**File**: [event-sourcing.md](event-sourcing.md)

Core patterns for immutable event recording:

- WorldEvent schema and hash chain integrity
- When to emit events (significance policy)
- Event granularity (historian principle)
- Causality tracking (CausalEventId, CausalChainId)
- Hash computation (canonical JSON)

### Schema Management

**File**: [schema-management.md](schema-management.md)

JSON Schema + QuickType workflow:

- Schema-first design (NEVER hand-write DTOs)
- Schema organization and versioning
- QuickType generation workflow
- Domain models vs DTOs separation
- Validation patterns

### Graph Modeling

**File**: [graph-modeling.md](graph-modeling.md)

ArangoDB patterns for relationships:

- Document vs edge collections
- Traversal patterns (ancestry, etymology)
- Graph query optimization
- Relationship types (evolves_from, derived_from, etc.)
- Multi-hop queries (AQL patterns)

### Domain Modeling

**File**: [domain-modeling.md](domain-modeling.md)

DDD patterns adapted for event sourcing:

- Aggregates in event-sourced systems
- Value objects and entities
- Event handlers and projections
- State materialization strategies
- Validation in event context

## Quick Reference

### When Creating New Events

1. Check [event-sourcing.md](event-sourcing.md) - Follow significance policy
2. Define schema in `schemas/*.schema.json`
3. Run `task generate-dtos` to create event DTOs
4. Implement event handler following domain modeling rules
5. Add hash chain validation

### When Adding Schema Types

1. Check [schema-management.md](schema-management.md) - Schema-first design
2. Follow [add-schema-type.md](../workflows/add-schema-type.md) workflow
3. Define in JSON Schema first
4. Generate DTOs with QuickType
5. Create separate domain models
6. Write mappers between domain and DTO

### When Modeling Relationships

1. Check [graph-modeling.md](graph-modeling.md) - Graph patterns
2. Identify relationship type (ancestry, etymology, causality)
3. Choose edge collection name
4. Define edge schema
5. Write AQL traversal queries
6. Add graph-based validation

### When Implementing Domain Logic

1. Check [domain-modeling.md](domain-modeling.md) - DDD patterns
2. Identify aggregate boundaries
3. Separate domain models from DTOs
4. Implement validation logic
5. Create event handlers for projections
6. Write state materialization queries

## Rule Priority

When rules conflict:

1. **Sim-world rules** override parent rules (only where explicitly stated)
2. **RFC specifications** are authoritative for architecture
3. **Schema Guidelines** (.github/instructions/schema-events.instructions.md) provide detailed patterns
4. **Parent rules** apply to general development practices

## Rule Evolution

These rules evolve based on:

- Learnings from implementation
- RFC updates and new architectural decisions
- Common patterns emerging from code reviews

When you identify a new pattern or best practice, consider:

1. Is it sim-world specific or generally applicable?
2. Should it be an update to existing rule or new rule?
3. Does it need an RFC or ADR?
4. Should it be added to workflow documentation?

See parent [self_improve.instructions.md](../../../.github/instructions/self_improve.instructions.md) for guidance on rule improvement.
