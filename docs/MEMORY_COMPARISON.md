# Memory Systems Comparison: Supermemory vs Letta

Both systems provide persistent memory for LLMs, but with different approaches.

## Quick Comparison

| Feature            | Supermemory (Hosted)          | Letta (Self-Hosted)            |
| ------------------ | ----------------------------- | ------------------------------ |
| **Setup**          | `npx install-mcp` (1 command) | Docker on Mac Mini             |
| **Hosting**        | Cloud (Supermemory servers)   | Your Mac Mini                  |
| **Cost**           | Check pricing (unknown)       | $1-2/month (embeddings only)   |
| **Data Location**  | Supermemory's servers         | Your PostgreSQL                |
| **Authentication** | OAuth                         | None (dev) / custom            |
| **Maintenance**    | Managed by Supermemory        | You manage                     |
| **Customization**  | Limited to their API          | Full control                   |
| **Best For**       | General memory, quick setup   | Project-specific, private data |

## Installation Status

### Supermemory - Check Installation

You ran:

```bash
npx -y install-mcp@latest https://api.supermemory.ai/mcp --client claude-code --oauth=yes --project default
```

**Verify it worked:**

1. **Check Claude Code settings:**

   - Open Claude Code
   - Go to Settings → Extensions → MCP Servers
   - Look for "supermemory" server

2. **Check config file manually:**

   ```bash
   # Windows
   notepad %APPDATA%\Claude\claude_desktop_config.json

   # Or find it:
   dir /s /b %APPDATA%\Claude\*.json
   ```

3. **Test it:**
   In Claude Code, try:
   ```
   "Save to Supermemory: Test memory"
   "Search Supermemory for: test"
   ```

### Letta - Installation Pending

Still needs Mac Mini deployment:

```bash
# On Mac Mini
cd sim-world
git pull
cp .env.example .env
nano .env  # Add OPENAI_API_KEY
task deploy
```

## Recommended Setup: Use Both!

### Strategy 1: Separation by Scope

**Supermemory (Global):**

- General programming knowledge
- Cross-project patterns
- Web clippings and articles
- Personal notes

**Letta (Project-Specific):**

- Sim-world architecture decisions
- Project-specific context
- Sensitive/private data
- Custom embeddings for domain

### Strategy 2: Primary + Backup

**Primary: Supermemory**

- Quick access
- Always available
- Easy to use

**Backup: Letta**

- Long-term archival
- Offline access
- Full control

## Cost Analysis

### Supermemory Pricing

Check: https://supermemory.ai/pricing

Typical SaaS pricing models:

- Free tier: Limited storage/queries
- Pro: ~$10-20/month for unlimited
- Enterprise: Custom pricing

**Estimate:** $0-20/month depending on tier

### Letta Pricing (Self-Hosted)

**Fixed costs:**

- OpenAI embeddings: $0.02 per 1M tokens
- Mac Mini: Already owned (electricity ~$1/month)

**Usage estimate:**

- 1,000 messages stored: $0.01
- 10,000 queries: $0.02
- **Total: $1-2/month**

### Cost Comparison Examples

**Light use (1,000 memories/month):**

- Supermemory: $0 (free tier) or $10
- Letta: $1

**Heavy use (10,000 memories/month):**

- Supermemory: $20 (pro tier)
- Letta: $2

**Winner:** Letta for cost, Supermemory for convenience

## Configuration Examples

### Supermemory MCP Config

After `npx install-mcp`, your `claude_desktop_config.json` should have:

```json
{
  "mcpServers": {
    "supermemory": {
      "url": "https://api.supermemory.ai/mcp",
      "auth": {
        "type": "oauth",
        "project": "default"
      }
    }
  }
}
```

### Letta MCP Config

Add to the same file:

```json
{
  "mcpServers": {
    "supermemory": {
      "url": "https://api.supermemory.ai/mcp",
      "auth": {
        "type": "oauth",
        "project": "default"
      }
    },
    "letta-simworld": {
      "url": "http://juis-mac-mini:8283",
      "name": "Sim-World Memory (Letta)",
      "description": "Project-specific memory on Mac Mini",
      "tags": ["simworld", "local"]
    }
  }
}
```

### Using Both Together

In Claude Code:

```
# Save to Supermemory (general)
"Save to Supermemory: C# async/await best practices"

# Save to Letta (sim-world specific)
"Save to Letta: Canonical time uses monotonic ticks from genesis"

# Query both
"Search all memories for: event sourcing patterns"
```

## Privacy Considerations

### Supermemory (Cloud)

- ⚠️ Data stored on Supermemory servers
- ⚠️ Subject to their privacy policy
- ⚠️ Potential data retention
- ✅ OAuth security
- ✅ Encrypted in transit

**Use for:**

- Non-sensitive code patterns
- Public documentation
- General knowledge

**Avoid:**

- API keys or secrets
- Proprietary algorithms
- Business-sensitive data

### Letta (Self-Hosted)

- ✅ Full data control (your Mac Mini)
- ✅ No third-party access
- ✅ Can encrypt database
- ✅ Private network (Tailscale)

**Use for:**

- Proprietary project details
- Sensitive architecture
- Private data
- Everything!

## Performance Comparison

### Supermemory

- **Latency:** ~100-300ms (internet dependent)
- **Reliability:** Cloud uptime (99.9%+)
- **Speed:** CDN-backed, generally fast

### Letta (Local Network)

- **Latency:** ~10-50ms (Tailscale LAN)
- **Reliability:** Depends on Mac Mini uptime
- **Speed:** Very fast on local network

## Migration Strategy

### Start with Supermemory

1. Install via `npx install-mcp` (already done!)
2. Start using immediately
3. No setup required

### Add Letta Later

1. Deploy on Mac Mini when ready
2. Migrate sim-world specific memories
3. Keep Supermemory for general use

### Or: Letta Only

1. Skip Supermemory if privacy is critical
2. Use Letta for everything
3. Full control, minimal cost

## Troubleshooting

### Supermemory Not Showing Up

1. **Check installation:**

   ```bash
   npx install-mcp@latest list --client claude-code
   ```

2. **Restart Claude Code completely**

3. **Check OAuth login:**

   - May need to authenticate in browser
   - Check for popup blockers

4. **Manual config:**
   Create `%APPDATA%\Claude\claude_desktop_config.json`:
   ```json
   {
     "mcpServers": {
       "supermemory": {
         "url": "https://api.supermemory.ai/mcp",
         "auth": {
           "type": "oauth",
           "project": "default"
         }
       }
     }
   }
   ```

### Letta Connection Issues

See [INFRASTRUCTURE_SETUP.md](INFRASTRUCTURE_SETUP.md#troubleshooting)

## Recommendation

**For you specifically:**

1. **Use Supermemory NOW** (already installed)

   - No waiting for Mac Mini setup
   - Start saving memories immediately
   - Learn the MCP workflow

2. **Add Letta LATER** (when deployed)
   - Migrate sim-world specific context
   - Keep sensitive data local
   - Benefit from both systems

**Best of both worlds:**

- Quick start with Supermemory
- Full control with Letta
- Total cost: $1-2/month (just Letta embeddings)

## Next Steps

### Immediate (Supermemory)

1. ✅ Already installed (you ran the command)
2. ⏭️ Restart Claude Code
3. ⏭️ Test: "Save to memory: Hello World"
4. ⏭️ Test: "Search memory for: Hello"

### Soon (Letta)

1. ⏭️ Push git changes: `git push`
2. ⏭️ Deploy on Mac Mini: `task deploy`
3. ⏭️ Add Letta to Claude Code config
4. ⏭️ Use both systems together

## Summary

| Aspect             | Winner         |
| ------------------ | -------------- |
| **Ease of Setup**  | Supermemory 🏆 |
| **Cost**           | Letta 🏆       |
| **Privacy**        | Letta 🏆       |
| **Speed (local)**  | Letta 🏆       |
| **Speed (remote)** | Supermemory 🏆 |
| **Maintenance**    | Supermemory 🏆 |
| **Customization**  | Letta 🏆       |

**Best choice:** Use both! Start with Supermemory now, add Letta when ready.
