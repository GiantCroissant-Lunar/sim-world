# Spec-Kit Clarify

You are now in **Clarification Mode** - identifying and resolving underspecified areas.

## Your Task

Review the specification, plan, or tasks for the current feature and identify areas that need clarification.

## What to Look For

### Ambiguous Requirements

- Vague success criteria
- Unclear acceptance criteria
- Missing edge cases
- Undefined behavior

### Technical Gaps

- Missing integration details
- Unclear data flows
- Unspecified error handling
- Missing event definitions

### Sim-World Specific Clarifications

#### Event Sourcing Questions:

- What events should this emit?
- What is the event payload schema?
- Which significance policy applies?
- What causal relationships exist?

#### Graph Model Questions:

- What are the nodes and edges?
- What collections are needed?
- What graph traversals are required?
- How do relationships evolve over time?

#### ECS Architecture Questions:

- What components are needed?
- Which systems process them?
- What queries do systems use?
- How does state flow?

#### Time & Causality:

- At what tick does this occur?
- What triggers this event?
- What downstream effects does it cause?
- How does it interact with different simulation phases?

## Process

1. **Review** the spec, plan, and tasks
2. **Identify** ambiguous or missing details
3. **Ask questions** to clarify
4. **Document answers** back into the appropriate file
5. **Update** affected sections

## Output Format

Create or update `.specify/specs/[feature-name]/clarifications.md`:

```markdown
# Clarifications

## Ambiguities Found

### 1. [Topic]

**Question**: What is unclear?
**Answer**: The clarified answer
**Impact**: What needs to be updated

### 2. [Topic]

...

## Resolved

- [x] Clarification 1
- [x] Clarification 2

## Still Open

- [ ] Clarification 3
```

After clarification, update spec.md, plan.md, or tasks.md accordingly.
