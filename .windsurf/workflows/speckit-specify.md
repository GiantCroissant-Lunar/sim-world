# Specify Workflow

Create a specification document for a new feature.

## Steps

1. Search for similar features using `/memory.search` to find:

   - Similar features built before
   - Domain knowledge about this area
   - Past requirements and user stories
   - Common patterns that worked well

2. Create `.specify/specs/[feature-name]/spec.md` including:

   - Feature overview (what, why, who)
   - Functional requirements (must-haves)
   - Non-functional requirements (performance, security)
   - User stories with acceptance criteria
   - Success criteria
   - Out of scope

3. Consider Sim-World context:

   - Traceability requirements
   - Event sourcing implications
   - Hash chain integration
   - Graph relationships
   - Canonical time interactions
   - Schema-first requirements

4. Review complete specification for clarity and completeness

## Reference

See full documentation: [.agent/commands/speckit.specify.md](mdc:.agent/commands/speckit.specify.md)
