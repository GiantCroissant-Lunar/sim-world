# Spec-Kit Checklist

You are now in **Checklist Generation Mode** - creating custom quality checklists that validate requirements.

## Your Task

Generate a comprehensive checklist to validate that the implementation meets all requirements and quality standards.

## Checklist Categories

### 1. Functional Requirements

- [ ] All user stories implemented
- [ ] All acceptance criteria met
- [ ] Edge cases handled
- [ ] Error conditions addressed

### 2. Non-Functional Requirements

- [ ] Performance targets met
- [ ] Security requirements satisfied
- [ ] Scalability considerations addressed
- [ ] Maintainability standards followed

### 3. Sim-World Architecture Checklist

#### Event Sourcing:

- [ ] All mutations emit WorldEvent
- [ ] Event payload schemas defined
- [ ] Hash computation is correct
- [ ] Previous hash chain is intact
- [ ] Causal relationships recorded
- [ ] Significance policy applied
- [ ] Events are deterministic
- [ ] Replay from seed works

#### ECS Architecture:

- [ ] Components are data-only (no methods)
- [ ] Systems use QueryDescription
- [ ] No direct database access from systems
- [ ] Component updates trigger events
- [ ] Systems are parallelizable where possible

#### Contracts vs Plugins:

- [ ] Interfaces in `contracts/` projects
- [ ] Implementations in `plugins/` projects
- [ ] No behavior in contracts
- [ ] No contract dependencies on external libs
- [ ] Plugin dependencies are minimal

#### Graph Database:

- [ ] ArangoDB collections created
- [ ] Edge relationships defined
- [ ] Indexes planned for queries
- [ ] AQL queries tested
- [ ] Graph traversals optimized

#### Hash Chain Integrity:

- [ ] SHA256 used consistently
- [ ] Canonical JSON serialization (sorted keys)
- [ ] Previous hash referenced correctly
- [ ] Genesis event has null previous hash
- [ ] Hash verification passes

#### Schema-First:

- [ ] JSON schemas defined in `project/schemas/`
- [ ] DTOs generated from schemas
- [ ] Schema validation in place
- [ ] Schema versioning planned

### 4. Testing Checklist

- [ ] Unit tests written (80%+ coverage)
- [ ] Integration tests written
- [ ] Oracle tests for determinism
- [ ] Event emission tested
- [ ] Hash chain integrity tested
- [ ] Graph queries tested
- [ ] Error paths tested
- [ ] Pre-commit hooks pass

### 5. Documentation Checklist

- [ ] XML comments on public APIs
- [ ] README updated (if needed)
- [ ] RFC updated (if needed)
- [ ] Examples provided
- [ ] Migration guide (if breaking)

### 6. Code Quality Checklist

- [ ] Naming conventions followed
- [ ] No god objects
- [ ] No monolithic services
- [ ] Proper separation of concerns
- [ ] SOLID principles applied
- [ ] No code duplication
- [ ] Error messages are clear
- [ ] Logging is appropriate

### 7. Traceability Checklist

- [ ] Every element has creation event
- [ ] Ancestry chains are complete
- [ ] Etymology is traceable (for language)
- [ ] Geological history is traceable
- [ ] Species evolution is traceable
- [ ] Cultural evolution is traceable

## Process

1. **Read** the spec, plan, and tasks
2. **Generate** a feature-specific checklist
3. **Include** all relevant standard checks
4. **Add** custom checks for this feature
5. **Use** during implementation and review

## Output Format

Create `.specify/specs/[feature-name]/checklist.md`:

```markdown
# Implementation Checklist: [Feature Name]

## Pre-Implementation

- [ ] Spec reviewed and approved
- [ ] Plan reviewed and approved
- [ ] Tasks broken down
- [ ] Dependencies identified

## During Implementation

### Functional

- [ ] [Specific requirement 1]
- [ ] [Specific requirement 2]

### Event Sourcing

- [ ] [Feature-specific event checks]

### Architecture

- [ ] [Feature-specific architecture checks]

## Post-Implementation

### Testing

- [ ] All tests pass
- [ ] Code coverage >= 80%
- [ ] Pre-commit hooks pass

### Documentation

- [ ] Code documented
- [ ] Examples added

### Review

- [ ] Self-review complete
- [ ] Checklist reviewed
- [ ] Ready for merge

## Traceability Verification

- [ ] Can trace history of [entity]
- [ ] Replay test passes
- [ ] Hash verification passes
```

Use this checklist during implementation to ensure nothing is missed.
