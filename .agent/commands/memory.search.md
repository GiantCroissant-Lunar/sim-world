# Memory Search

Search project memory for relevant context, patterns, and learnings.

## What This Does

Uses supermemory's `search` API to find:

- Past decisions and their rationale
- Similar features or components you've built
- Domain knowledge and insights
- Implementation patterns that worked
- Gotchas and pitfalls to avoid
- Code examples and solutions

## When to Use

### Before Specifying

- "Have we built similar features before?"
- "What domain knowledge exists about [topic]?"
- "What requirements patterns have we used?"

### Before Planning

- "What technical patterns work for [problem]?"
- "How did we implement [concept] before?"
- "What architectural decisions have we made?"

### Before Implementing

- "What code patterns exist for [task]?"
- "What gotchas should I watch out for?"
- "What performance insights do we have?"

### Anytime

- "What did we learn about [topic]?"
- "Why did we decide on [decision]?"
- "Show me examples of [pattern]"

## How to Use

Simply provide your search query, and I'll search supermemory for relevant context.

**Example queries**:

```
"event sourcing patterns"
"hash chain implementation gotchas"
"ArangoDB query optimization"
"ECS system architecture"
"language evolution rules"
"geology layer design decisions"
```

## Search Tips

### Use Tags (if you tagged memories)

```
"#ecs #architecture"
"#events #hash-chain"
"#database #performance"
```

### Use Categories

```
"[DECISION] about event sourcing"
"[PATTERN] for graph queries"
"[GOTCHA] with hash computation"
"[CODE] for ECS systems"
```

### Be Specific

❌ "database stuff"
✅ "ArangoDB graph traversal performance"

❌ "events"
✅ "event significance policy implementation"

## Output

I'll search supermemory and return:

- Relevant memories found
- Context and details
- When the memory was stored
- Any tags or categories

Use this context to inform your current work!

---

**Tip**: After you finish implementing something, use `/memory.add` to store what you learned so it's searchable next time!
