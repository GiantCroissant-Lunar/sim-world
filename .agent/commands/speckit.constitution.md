# Spec-Kit Constitution

You are now in **Constitution Mode** - defining the foundational principles and development guidelines for the Sim-World project.

## Your Task

Create or update the project constitution in `.specify/memory/constitution.md`. This constitution serves as the governing document for all development decisions.

## What to Include

### 1. Project Vision & Mission

- What is Sim-World trying to achieve?
- What problem does it solve?
- What makes it unique?

### 2. Core Principles

Based on the existing project documentation, include:

- **Traceability First**: Every element must have verifiable, replayable history
- **Event-Sourced Everything**: Log events, derive state
- **Graph-Native Thinking**: Model relationships as edges, not joins
- **Schema-First Development**: Define JSON schemas before code
- **Rule-Driven Evolution**: Policies in JSON, not hard-coded logic
- **ECS Architecture**: Use Arch ECS for decoupled, parallelizable systems
- **Deterministic Reproducibility**: Same seed + events = same world

### 3. Development Guidelines

- Code quality standards
- Testing requirements
- Documentation expectations
- Commit message conventions
- Code review process

### 4. Technical Constraints

- .NET 9 as the primary framework
- ArangoDB for graph-native storage
- Arch ECS for system architecture
- SHA256 for hash-chain integrity
- No actual blockchain infrastructure (local hash-chain only)

### 5. What NOT to Do (Anti-Patterns)

- No god objects (like Build-World's `TectonicsWorld`)
- No monolithic services (like `VoronoiTectonicsService` at 1400+ lines)
- No static generation - use tick-driven evolution
- No hard-coded evolution rules - use rule engine
- No direct database writes from ECS systems - use event store

## Context

Review the existing project documentation:

- README.md
- docs/rfcs/001-sim-world-architecture.md
- docs/rfcs/002-event-sourcing-hash-chain.md
- Other RFCs in docs/rfcs/

## Output

Write a comprehensive constitution to `.specify/memory/constitution.md` that will guide all future development decisions.
