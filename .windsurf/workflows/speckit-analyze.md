# Analyze Workflow

Perform cross-artifact consistency and coverage analysis.

## Steps

1. Collect all spec artifacts:

   - `.specify/specs/[feature-name]/spec.md`
   - `.specify/specs/[feature-name]/plan.md`
   - `.specify/specs/[feature-name]/tasks.md`

2. Analyze for:

   - **Vertical Consistency**: Spec → Plan → Tasks → Code alignment
   - **Horizontal Consistency**: Event sourcing, hash-chain, traceability, graph model
   - **Constitution Alignment**: Project principles, anti-patterns, ECS compliance
   - **Completeness**: Edge cases, error handling, migrations, testing

3. Check Sim-World specifics:

   - Event sourcing (all mutations emit events, schemas defined, hash deterministic)
   - Graph model (collections, edges, traversals, indexes)
   - ECS architecture (components data-only, no direct DB access)
   - Traceability (creation events, ancestry chains, replayable history)
   - Domain layers (correct layer, respects order, no upward causality)

4. Create `.specify/specs/[feature-name]/analysis.md` with:
   - Summary (alignment scores: ✅/⚠️/❌)
   - Critical issues (must fix)
   - Warnings (should fix)
   - Suggestions (nice to have)
   - Gaps identified
   - Constitution violations
   - Recommendations

## Reference

See full documentation: [.agent/commands/speckit.analyze.md](mdc:.agent/commands/speckit.analyze.md)
