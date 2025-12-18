# Quick Answers

Common questions and where to find answers.

## Event Sourcing

**Q: How do I add a new event type?**
A: Follow [workflows/add-event-type.md](workflows/add-event-type.md)

**Q: When should I emit an event?**
A: See [rules/event-sourcing.md](rules/event-sourcing.md) - significance policy section

**Q: How do hash chains work?**
A: See [RFC-002](../docs/rfcs/002-event-sourcing-hash-chain.md) section 3.2

## Schemas

**Q: How do I modify a schema?**
A: See [rules/schema-management.md](rules/schema-management.md) - schema-first design

**Q: Why can't I hand-write DTOs?**
A: DTOs are generated from JSON Schemas via QuickType for consistency. Domain models are separate.

**Q: How do I version schemas?**
A: See [rules/schema-management.md](rules/schema-management.md) - versioning section

## Graph Database

**Q: How do I query graph relationships?**
A: See [rules/graph-modeling.md](rules/graph-modeling.md) - AQL patterns section

**Q: What edge collections exist?**
A: See [rules/graph-modeling.md](rules/graph-modeling.md) - edge collections section

**Q: How do I optimize graph queries?**
A: Use indexes, limit traversal depth, see performance section in [rules/graph-modeling.md](rules/graph-modeling.md)

## Storage

**Q: How do I register in-memory storage providers for tests?**
A: Use `AddInMemoryDocumentStore()`, `AddInMemoryGraphStore()`, and/or `AddInMemoryEventStore()` from the `SimWorld.Storage.InMemory` plugin.

**Q: How do I register ArangoDB storage providers?**
A: Use `AddArangoDbEventStore(options)` (events) and `AddArangoDbGraphStore(options)` (graphs). Materialized document storage is currently provided by the LiteDB or InMemory document stores.

**Q: How do I register the embedded LiteDB document store?**
A: Use `AddLiteDbDocumentStore(configure)` from `SimWorld.Storage.Documents.LiteDB`.

## Domain Layers

**Q: What are the domain layers?**
A: Species, Language, Culture, Geology, Climate, Hydrology, Political, History

**Q: Where are domain layers defined?**
A: See [RFC-001](../docs/rfcs/001-sim-world-architecture.md) section 3.2

## Build & Test

**Q: When should I run build and tests?**
A: IMMEDIATELY after finishing any code changes, before proceeding with any other tasks

**Q: What if build fails?**
A: STOP. Fix compilation errors before continuing.

**Q: What if tests fail?**
A: STOP. Fix failing tests before continuing.

## Common Commands

**Q: How do I generate DTOs?**
A: `task generate-dtos`

**Q: How do I validate schemas?**
A: `task validate-schemas`

**Q: How do I validate hash chains?**
A: `task validate-hash-chain --world-id=<id>`

**Q: How do I replay events?**
A: `task replay-events --world-id=<id>`

See [commands/README.md](commands/README.md) for all available commands.
