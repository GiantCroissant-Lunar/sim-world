# Sim-World Agent Configuration

This directory contains AI agent configuration specific to the **sim-world** subproject.

## Overview

Sim-world is focused on traceable, event-sourced procedural world simulation:

- **Event Sourcing**: Hash-chained, blockchain-style event recording
- **Graph Storage**: ArangoDB for evolutionary trees and relationships
- **Multi-Script Languages**: Latin + CJK-style symbolic scripts with etymology
- **Traceable PCG**: Every element has verifiable, replayable history
- **Future**: Species evolution, culture dynamics, political systems

## Structure

```
.agent/
├── rules/              # Sim-world specific rules
├── commands/           # Event processing and world simulation commands
├── workflows/          # Event sourcing and simulation workflows
├── adapters/           # External service integrations (APIs, databases)
├── providers/          # Platform-specific hints (references parent)
└── README.md          # This file
```

## Parent Project Rules

Sim-world inherits rules from the parent pigeon-pea project:

- **Git & Commits**: [`../../../.agent/rules/git-commit-rules.md`](../../../.agent/rules/git-commit-rules.md)
- **Code Quality**: [`../../../.agent/rules/code-quality.md`](../../../.agent/rules/code-quality.md)
- **Documentation**: [`../../../.agent/rules/documentation-management.md`](../../../.agent/rules/documentation-management.md)
- **.NET Architecture**: [`../../../.agent/rules/dotnet-architecture.md`](../../../.agent/rules/dotnet-architecture.md)

**IMPORTANT**: All parent rules apply unless explicitly overridden by sim-world-specific rules.

## Sim-World Specific Rules

See [`rules/`](rules/) for sim-world-specific guidance:

- **🤖 Agent Automation** (CRITICAL): [`rules/agent-automation.md`](rules/agent-automation.md) - Build/test automation rules
- **Event Sourcing & Hash Chains**: [`rules/event-sourcing.md`](rules/event-sourcing.md) - Immutable event recording
- **Schema Management**: [`rules/schema-management.md`](rules/schema-management.md) - JSON Schema + QuickType
- **Graph Modeling**: [`rules/graph-modeling.md`](rules/graph-modeling.md) - ArangoDB patterns
- **Domain Modeling**: [`rules/domain-modeling.md`](rules/domain-modeling.md) - DDD for event sourcing

## External Integrations

Sim-world uses parent adapters for platform integration (Claude, GitHub, etc.) and may define simulation-specific adapters (see [`adapters/`](adapters/)) for:

- ArangoDB graph database
- Event replay services
- World state materialization
- External visualization tools

Currently inherits all parent adapters.

## Available Commands

Sim-world provides specialized commands (see [`commands/`](commands/)):

- `generate-dtos`: Generate DTOs from JSON schemas using QuickType
- `validate-schemas`: Validate all JSON schemas
- `replay-events`: Replay event chain to reconstruct world state
- `validate-hash-chain`: Verify hash chain integrity
- `export-world`: Export world state to JSON

## Workflows

Common development workflows (see [`workflows/`](workflows/)):

- **Add Event Type**: Add new event types to the system
- **Add Schema Type**: Add new types to world/event schemas
- **Implement Event Handler**: Create handlers for event processing
- **Setup Graph Relationships**: Define new edge types in ArangoDB

## Quick Start for Agents

When working on sim-world:

1. **🤖 READ AUTOMATION RULES FIRST** - [`rules/agent-automation.md`](rules/agent-automation.md) - **MANDATORY**
2. **Read parent rules** - Git, code quality, .NET architecture all apply
3. **Check sim-world rules** - Event sourcing, schema management, graph modeling
4. **Use commands** - Don't manually run QuickType or validation scripts
5. **Follow workflows** - Structured processes for event types, schema changes, etc.

**CRITICAL**: After ANY .NET code changes, agents MUST run `dotnet build` and `dotnet test` automatically. NEVER ask users to run these manually. See [`rules/agent-automation.md`](rules/agent-automation.md).

## Key Principles

### 1. Event-First Design

Sim-world uses **event sourcing** as the foundation:

- Every world change is a `WorldEvent`
- Events are immutable and hash-chained
- State is derived from replaying events
- See [`rules/event-sourcing.md`](rules/event-sourcing.md)

### 2. Schema-First Design

Sim-world uses **JSON Schema + QuickType** for all serialization:

- Define types in `schemas/*.schema.json`
- Generate DTOs with `generate-dtos` command
- Keep domain models separate from DTOs
- See [`rules/schema-management.md`](rules/schema-management.md)

### 3. Graph-Native Thinking

Sim-world uses **ArangoDB** for relationships:

- Document collections for entities (species, languages, cultures)
- Edge collections for relationships (evolves_from, derived_from)
- Think in terms of traversals and ancestry
- See [`rules/graph-modeling.md`](rules/graph-modeling.md)

### 4. Traceable Everything

Every element must have verifiable history:

- Languages → etymology chains
- Species → evolutionary trees
- Cultures → migration/split events
- Terrain → geological events

## Relationship to Build-World

Sim-world is a ground-up refactoring of build-world:

- **Build-world**: Static generation, one-shot world creation
- **Sim-world**: Time-stepped simulation, traceable evolution

Key differences:

| Aspect       | Build-World | Sim-World                    |
| ------------ | ----------- | ---------------------------- |
| Storage      | JSON files  | ArangoDB (graph DB)          |
| Generation   | One-shot    | Event-sourced, time-stepped  |
| Traceability | None        | Full hash-chained history    |
| Languages    | Basic       | Multi-script with etymology  |
| Evolution    | Static      | Dynamic over simulation time |

See [RFC-001](../docs/rfcs/001-sim-world-architecture.md) for full architectural comparison.

## Resources

- **[RFC-001](../docs/rfcs/001-sim-world-architecture.md)** - Overall architecture
- **[RFC-002](../docs/rfcs/002-event-sourcing-hash-chain.md)** - Event sourcing details
- **[RFC-003](../docs/rfcs/003-multi-script-language-evolution.md)** - Language systems
- **[Schema Guidelines](../../../.github/instructions/schema-events.instructions.md)** - Schema-first patterns
