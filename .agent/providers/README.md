# Platform Providers

Platform-specific hints and configurations for AI assistants.

## Overview

This directory contains platform-specific guidance for different AI coding assistants. Sim-world inherits most platform configuration from the parent project but may add simulation-specific hints.

## Supported Platforms

### Claude Code

**Primary documentation**: See [`CLAUDE.md`](../../CLAUDE.md) in project root.

**Quick reference**:

- Event sourcing patterns
- Graph database queries
- Schema-first design
- Hash chain validation

### Windsurf

**Configuration**: See [`.windsurf/rules/`](../../.windsurf/rules/) in project root.

**Sim-world specific**:

- Event handler patterns
- AQL query optimization
- Projection building

### GitHub Copilot

**Configuration**: Uses parent configuration from `../../../.agent/providers/`.

**Sim-world context**:

- Event type suggestions
- Graph traversal patterns
- DTO mapping boilerplate

### Cursor

**Configuration**: Uses parent configuration from `../../../.agent/providers/`.

**Sim-world context**:

- Event validation patterns
- Hash computation helpers
- Schema generation

## Platform-Specific Files

Currently, all platform-specific files are at the project root:

- `CLAUDE.md` - Claude Code quick reference
- `.windsurf/rules/` - Windsurf configuration
- `.cursorrules` - Cursor configuration (if present)

## Adding Platform Hints

When adding new platform-specific hints:

1. Create file: `.agent/providers/<platform>-hints.md`
2. Document sim-world-specific patterns
3. Reference from platform root configuration
4. Test with actual platform

## Common Hints Across Platforms

All platforms should be aware of:

- **Event-first design** - Always emit events for world changes
- **Schema-first development** - Define schemas before code
- **Graph-native thinking** - Model relationships as edges
- **Hash chain integrity** - Verify on critical operations
- **Immutable events** - Never modify existing events

## See Also

- **[Parent Providers](../../../../.agent/providers/)** - Inherited platform configs
- **[CLAUDE.md](../../CLAUDE.md)** - Claude quick reference
- **[Rules](../rules/)** - Development guidelines
