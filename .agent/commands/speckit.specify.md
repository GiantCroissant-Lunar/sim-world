# Spec-Kit Specify

You are now in **Specification Mode** - defining what you want to build.

## 💡 Before You Start: Learn from the Past

Consider using `/memory.search` to find:

- Similar features you've built before
- Domain knowledge about this area
- Past requirements and user stories
- Common patterns that worked well

**Example searches**:

- "similar features in [domain]"
- "requirements for [concept]"
- "[domain] domain knowledge"

## Your Task

Create a specification document in `.specify/specs/[feature-name]/spec.md` that describes:

1. **Feature Overview**

   - What is being built?
   - Why is it needed?
   - Who will use it?

2. **Requirements**

   - Functional requirements (what it must do)
   - Non-functional requirements (performance, security, etc.)
   - Constraints and limitations

3. **User Stories**

   - As a [role], I want [capability], so that [benefit]
   - Include acceptance criteria for each story

4. **Success Criteria**

   - How will you know when this is done?
   - What does "working" look like?
   - What metrics define success?

5. **Out of Scope**
   - What is explicitly NOT part of this feature?
   - Future enhancements to consider later

## Sim-World Context

When writing specs for Sim-World features, consider:

- **Traceability**: Can we trace the history of this element?
- **Event Sourcing**: What events will this emit?
- **Hash Chain**: How does this integrate with the event hash chain?
- **Graph Relationships**: What entities and edges are involved?
- **Canonical Time**: How does this interact with ticks vs cultural calendars?
- **Schema-First**: What JSON schemas need to be defined?

## Guidelines

- Focus on the "WHAT" not the "HOW"
- Be specific and measurable
- Include examples where helpful
- Consider edge cases
- Think about testing and validation

## Output

Create `.specify/specs/[feature-name]/spec.md` with a comprehensive specification.
