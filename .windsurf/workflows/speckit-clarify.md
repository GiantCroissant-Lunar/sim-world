# Clarify Workflow

Identify and resolve underspecified areas in the specification.

## Steps

1. Review `.specify/specs/[feature-name]/` files (spec, plan, tasks)

2. Identify issues:

   - **Ambiguous requirements**: Vague criteria, missing edge cases, undefined behavior
   - **Technical gaps**: Missing integration, unclear data flows, unspecified error handling
   - **Sim-World specific**:
     - Event sourcing: What events? Payload schemas? Significance policy? Causal relationships?
     - Graph model: What nodes/edges? Collections? Traversals? Evolution?
     - ECS architecture: What components/systems? Queries? State flow?
     - Time & causality: At what tick? What triggers? Downstream effects?

3. Create/update `.specify/specs/[feature-name]/clarifications.md`:

   ```markdown
   # Clarifications

   ## Ambiguities Found

   ### 1. [Topic]

   **Question**: What is unclear?
   **Answer**: The clarified answer
   **Impact**: What needs updating

   ## Resolved

   - [x] Clarification 1

   ## Still Open

   - [ ] Clarification 2
   ```

4. Update affected files (spec.md, plan.md, tasks.md) based on clarifications

## Reference

See full documentation: [.agent/commands/speckit.clarify.md](mdc:.agent/commands/speckit.clarify.md)
