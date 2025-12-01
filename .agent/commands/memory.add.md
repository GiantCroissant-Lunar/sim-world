# Memory Add

Store a decision, insight, pattern, or learning to project memory for future reference.

## What This Does

Uses supermemory's `addMemory` API to save:

- **Decisions** - What you decided and why
- **Patterns** - Solutions that worked well
- **Gotchas** - Pitfalls to avoid
- **Insights** - Knowledge gained
- **Code Examples** - Reusable patterns
- **Performance Tips** - Optimization learnings

## When to Use

### After Making Decisions

- Architecture choices and rationale
- Technology selections
- Design pattern choices
- Trade-off decisions

### After Implementation

- What worked well
- What didn't work
- Gotchas encountered
- Performance insights
- Code patterns created

### After Resolving Issues

- Problem and solution
- Root cause analysis
- Future prevention

### After Discovery

- Domain knowledge learned
- Technical insights
- Best practices identified

## How to Use

Provide what you want to store, and I'll add it to supermemory with proper formatting.

## Recommended Format

Use **category prefixes** for easy searching:

### [DECISION]

```
[DECISION] Use Arch ECS for component storage because it's cache-friendly and supports parallel queries #ecs #architecture #performance
```

### [PATTERN]

```
[PATTERN] Event significance policy: only emit events on >5% state change to prevent spam in the hash chain #events #pattern #geology
```

### [GOTCHA]

```
[GOTCHA] Hash computation MUST use sorted JSON keys or determinism breaks. Use CanonicalJson.Serialize() #events #hash-chain #determinism
```

### [INSIGHT]

```
[INSIGHT] ArangoDB graph traversals are 10x faster with indexes on _from and _to fields in edge collections #database #performance #arangodb
```

### [CODE]

```
[CODE] ECS QueryDescription pattern: var query = new QueryDescription().WithAll<Component1, Component2>(); World.Query(in query, handler); #ecs #code #pattern
```

### [DOMAIN]

```
[DOMAIN] Languages evolve through sound changes, semantic drift, and borrowing. Each must be tracked as separate events #language #domain
```

## Tagging Strategy

Add relevant tags (with #) to make memories searchable:

**Domain tags**:

- #geology, #language, #species, #culture, #settlement, #political

**Technical tags**:

- #ecs, #events, #hash-chain, #arangodb, #graph, #performance

**Type tags**:

- #architecture, #pattern, #code, #gotcha, #decision

**Phase tags**:

- #constitution, #specify, #plan, #implement

## Examples

### Good Memory Entry

```
[DECISION] Separated Contracts (interfaces) from Plugins (implementations) to enable clean dependency boundaries and testability. Contracts have ZERO external dependencies. #architecture #decision #contracts-plugins
```

### Another Good Entry

```
[GOTCHA] ECS systems must NEVER write directly to ArangoDB. Always go through: System → DomainService → EventStore → Repository → ArangoDB. Direct writes break event sourcing. #ecs #events #architecture #gotcha
```

### Domain Knowledge

```
[DOMAIN] Canonical time (ticks) exists before cultural calendars. Calendars are projections of canonical time. Never use calendar dates in core simulation. #time #domain #canonical-time
```

## What NOT to Store

❌ Trivial information: "I used a for loop"
❌ Temporary notes: "TODO: Fix this later"
❌ Duplicate knowledge: Search first!
❌ Overly specific: "Variable x in file y is 5"

✅ Reusable decisions
✅ Non-obvious patterns
✅ Hard-won insights
✅ Domain knowledge

## Output

I'll add the memory to supermemory and confirm:

- What was stored
- Suggested tags
- How to search for it later

---

**Tip**: Use `/memory.search` before starting work to learn from past experiences!
