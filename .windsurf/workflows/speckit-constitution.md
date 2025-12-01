# Constitution Workflow

Define or update foundational principles and development guidelines.

## Steps

1. Review existing project documentation:

   - README.md
   - docs/rfcs/001-sim-world-architecture.md
   - docs/rfcs/002-event-sourcing-hash-chain.md
   - All other RFCs in docs/rfcs/

2. Create/update `.specify/memory/constitution.md` including:

   - **Project vision & mission**: What Sim-World achieves, problems solved, uniqueness
   - **Core principles**:
     - Traceability First (verifiable, replayable history)
     - Event-Sourced Everything (log events, derive state)
     - Graph-Native Thinking (edges not joins)
     - Schema-First Development (JSON schemas before code)
     - Rule-Driven Evolution (policies in JSON)
     - ECS Architecture (decoupled, parallelizable systems)
     - Deterministic Reproducibility (same seed + events = same world)
   - **Development guidelines**: Code quality, testing, documentation, commits, reviews
   - **Technical constraints**: .NET 9, ArangoDB, Arch ECS, SHA256, local hash-chain
   - **Anti-patterns (what NOT to do)**:
     - No god objects
     - No monolithic services
     - No static generation (use tick-driven evolution)
     - No hard-coded rules (use rule engine)
     - No direct DB writes from ECS systems (use event store)

3. Ensure constitution guides all future development decisions

## Reference

See full documentation: [.agent/commands/speckit.constitution.md](mdc:.agent/commands/speckit.constitution.md)
