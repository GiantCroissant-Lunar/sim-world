# Letta MCP Integration Guide

Use Letta as a memory backend for your existing LLM tools (Claude Code, Windsurf, Cursor) via MCP.

## Cost Breakdown

**What you pay for:**

- ✅ Embeddings only: text-embedding-3-small ($0.02/1M tokens)
- 💰 Estimated: $1-2/month for normal usage

**What's FREE:**

- ✅ LLM: Use your existing Claude Code / Windsurf / Copilot subscription
- ✅ No additional LLM API costs

## How It Works

```
You ask Claude Code a question
        ↓
Claude Code queries Letta MCP Server
        ↓
Letta searches memory (using embeddings)
        ↓
Letta returns relevant context
        ↓
Claude Code generates response (using YOUR subscription)
```

## Setup: Claude Code + Letta MCP

### 1. Enable Letta MCP Server (Already Done)

The docker-compose.yml is configured for MCP mode:

- Exposes port 8283 for MCP connections
- Only uses embeddings (no LLM needed)
- Accessible via Tailscale at `juis-mac-mini:8283`

### 2. Configure Claude Code MCP

Create MCP configuration file:

**Location:** `%APPDATA%\Claude\claude_desktop_config.json` (Windows)

```json
{
  "mcpServers": {
    "letta": {
      "url": "http://juis-mac-mini:8283",
      "description": "Sim-world project memory and context",
      "tools": [
        {
          "name": "search_memory",
          "description": "Search Letta memory for relevant context about sim-world project"
        },
        {
          "name": "save_memory",
          "description": "Save important information to Letta memory"
        },
        {
          "name": "get_conversation_history",
          "description": "Retrieve past conversation context"
        }
      ]
    }
  }
}
```

### 3. Verify Connection

**Test from Claude Code:**

```
You: "Use Letta to check what we've decided about canonical time"
Claude: [Queries letta MCP] → [Returns context from memory]
```

## Setup: Windsurf + Letta MCP

Windsurf supports MCP via configuration:

**Location:** Windsurf settings or `windsurf.config.json`

```json
{
  "mcp": {
    "servers": [
      {
        "name": "letta",
        "url": "http://juis-mac-mini:8283",
        "enabled": true
      }
    ]
  }
}
```

## Setup: Cursor + Letta MCP

Cursor can connect via MCP extension or API:

```json
{
  "mcp.servers": {
    "letta": {
      "endpoint": "http://juis-mac-mini:8283",
      "type": "http"
    }
  }
}
```

## Using Letta Memory in Your Workflow

### Example 1: Save Design Decision

**You (in Claude Code):**

```
Save to Letta: We decided canonical time uses monotonic ticks starting at 0,
independent of any cultural calendar system.
```

**Claude Code:**

1. Uses Letta MCP `save_memory` tool
2. Letta converts text → embedding (costs ~0.001 tokens)
3. Stores in PostgreSQL with vector

### Example 2: Query Past Decisions

**You (in Windsurf):**

```
What did we decide about language evolution?
```

**Windsurf:**

1. Queries Letta MCP `search_memory`
2. Letta finds similar embeddings
3. Returns: "Primordial language is the root, cultural languages derive with sound changes..."
4. Windsurf uses this context to answer

### Example 3: Long-term Project Context

**Scenario:** You close Claude Code, open it tomorrow

**Traditional (without Letta):**

- ❌ Loses all context
- ❌ Must re-explain project

**With Letta MCP:**

- ✅ Claude Code queries Letta automatically
- ✅ Gets project context from memory
- ✅ Continues where you left off

## Cost Optimization

### Embedding Usage

**Per operation costs:**

- Store memory: ~500 tokens/message = $0.00001 (negligible)
- Query memory: ~100 tokens/query = $0.000002 (negligible)

**Monthly estimates:**

- 1,000 messages stored: $0.01
- 10,000 queries: $0.02
- **Total: ~$0.03/month for heavy usage**

### When to Use Letta

**Save to Letta when:**

- ✅ Design decisions made
- ✅ Architecture choices
- ✅ Implementation patterns
- ✅ Bug resolutions
- ✅ User requirements

**Query Letta when:**

- ✅ "What did we decide about X?"
- ✅ "How does Y work in our system?"
- ✅ "Why did we choose Z?"
- ✅ Starting new session (load context)

## MCP Tools Available

### 1. `search_memory(query: string)`

Search past conversations and saved context.

```python
# Example
search_memory("canonical time design")
→ Returns relevant past discussions
```

### 2. `save_memory(content: string, tags?: string[])`

Save important information for later retrieval.

```python
save_memory(
    "Canonical time uses ticks, not calendars",
    tags=["design", "time-system"]
)
```

### 3. `get_conversation_history(limit?: number)`

Retrieve recent conversation history.

```python
get_conversation_history(limit=20)
→ Last 20 messages with context
```

### 4. `update_memory(id: string, content: string)`

Update existing memory entry (for corrections).

```python
update_memory(
    id="mem_123",
    content="Updated: Ticks start at 0, not 1"
)
```

## Alternative: Direct HTTP API

If MCP isn't supported by your tool, use Letta's HTTP API directly:

### Search Memory

```bash
curl -X POST http://juis-mac-mini:8283/v1/memory/search \
  -H "Content-Type: application/json" \
  -d '{
    "query": "canonical time decisions",
    "limit": 5
  }'
```

### Save Memory

```bash
curl -X POST http://juis-mac-mini:8283/v1/memory/save \
  -H "Content-Type: application/json" \
  -d '{
    "content": "Canonical time uses monotonic ticks...",
    "tags": ["design", "architecture"]
  }'
```

## Troubleshooting

### Claude Code can't connect to Letta

**Check Tailscale:**

```bash
ping juis-mac-mini
curl http://juis-mac-mini:8283/health
```

**Check Letta logs:**

```bash
task remote:logs
# Or on Mac Mini:
docker compose logs -f letta
```

### Embeddings too expensive

**Current model:** text-embedding-3-small ($0.02/1M tokens)

**Free alternative (future):**
Switch to local embeddings (no API cost):

- sentence-transformers (HuggingFace)
- Ollama with nomic-embed-text
- Run on Mac Mini (no API calls)

Update docker-compose.yml:

```yaml
LETTA_EMBEDDING_ENDPOINT_TYPE: ollama
LETTA_EMBEDDING_MODEL: nomic-embed-text
```

### MCP connection slow

Letta queries can take 100-500ms. To optimize:

1. Use tags for faster filtering
2. Cache frequent queries client-side
3. Batch multiple queries

## Advanced: Custom MCP Tools

Create custom tools for sim-world specific queries:

```json
{
  "mcpServers": {
    "letta": {
      "url": "http://juis-mac-mini:8283",
      "tools": [
        {
          "name": "get_rfc_decisions",
          "description": "Get architecture decisions from RFCs",
          "endpoint": "/v1/memory/search",
          "params": { "tags": ["rfc", "architecture"] }
        },
        {
          "name": "get_canonical_time_info",
          "description": "Get info about canonical time system",
          "endpoint": "/v1/memory/search",
          "params": { "tags": ["time", "canonical"] }
        }
      ]
    }
  }
}
```

## Summary

**Before (paying for LLM):**

- LLM API: $20-50/month
- Embeddings: $2/month
- Total: $22-52/month

**After (using existing subscriptions):**

- LLM: FREE (Claude Code / Windsurf / Copilot)
- Embeddings: $1-2/month
- Total: $1-2/month (98% cost reduction!)

**You get:**

- ✅ Persistent memory across sessions
- ✅ Context survives tool restarts
- ✅ Queryable project knowledge base
- ✅ Works with ANY LLM tool via MCP
- ✅ Almost no cost

Next step: Deploy to Mac Mini and configure your preferred LLM tool!
