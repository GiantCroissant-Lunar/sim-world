# Plan Workflow

Create a technical implementation plan for a feature.

## Steps

1. Read the specification from `.specify/specs/[feature-name]/spec.md`

2. Create `.specify/specs/[feature-name]/plan.md` with:

   - Technical approach (architecture overview)
   - Implementation steps (phases with dependencies)
   - Data models (entities, relationships, event schemas)
   - Integration points (contracts, interfaces, event flows)
   - Testing strategy

3. Apply Sim-World architecture patterns:

   - **Contracts** (interfaces/models) in `contracts/` - NO behavior
   - **Plugins** (implementations) in `plugins/` - HAS behavior
   - **ECS Architecture** - Components (data), Systems (behavior)
   - **Event Sourcing** - All mutations emit WorldEvent
   - **Domain Layers** - Respect canonical order (1. World → 10. Language)

4. Reference relevant RFCs and constitution

5. Ensure plan aligns with project principles

## Reference

See full documentation: [.agent/commands/speckit.plan.md](mdc:.agent/commands/speckit.plan.md)
