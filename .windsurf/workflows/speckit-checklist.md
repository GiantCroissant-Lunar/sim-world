# Checklist Workflow

Generate a comprehensive quality checklist for the feature.

## Steps

1. Read spec, plan, and tasks from `.specify/specs/[feature-name]/`

2. Create `.specify/specs/[feature-name]/checklist.md` including:

   - Pre-implementation checks
   - Functional requirements
   - Non-functional requirements
   - Sim-World architecture checks:
     - Event sourcing (mutations emit events, schemas defined, hash integrity)
     - ECS architecture (components data-only, systems use queries)
     - Contracts vs plugins (interfaces vs implementations)
     - Graph database (collections, edges, AQL queries)
     - Hash chain integrity (SHA256, canonical JSON, previous hash)
     - Schema-first (JSON schemas, generated DTOs)
   - Testing checklist (80%+ coverage, oracle tests, event tests)
   - Documentation checklist (XML comments, README, RFC)
   - Code quality checklist (naming, SOLID, no duplication)
   - Traceability checklist (creation events, ancestry, etymology)
   - Post-implementation checks

3. Use checklist during implementation and review

4. Verify all items before marking feature complete

## Reference

See full documentation: [.agent/commands/speckit.checklist.md](mdc:.agent/commands/speckit.checklist.md)
