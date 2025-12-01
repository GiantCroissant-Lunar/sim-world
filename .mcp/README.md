# MCP Server Configuration

This directory contains MCP (Model Context Protocol) server configurations for Claude Code and other AI tools.

## Setup

**⚠️ IMPORTANT: Never commit files with actual API keys!**

1. Copy example files and remove `.example` extension:

```bash
# For Claude Code
cp claude-code-config.json.example claude-code-config.json

# Or copy to root for other tools
cp ../.mcp.json.example ../.mcp.json
```

2. Replace `${SUPERMEMORY_API_KEY}` with your actual Supermemory API key

3. Update server URLs if needed (e.g., Letta server location)

## Files

- `claude-code-config.json.example` - Template for Claude Code MCP configuration
- `claude-code-config.json` - **GITIGNORED** - Your actual config with API keys
- `../.mcp.json.example` - Template for general MCP configuration
- `../.mcp.json` - **GITIGNORED** - Your actual config with API keys

## Security

These config files are in `.gitignore` to prevent accidental commits of API keys.

If you accidentally commit a file with secrets:

1. Rotate the API key immediately
2. Remove the file from git history: `git filter-branch --force --index-filter "git rm --cached --ignore-unmatch .mcp/" --prune-empty --tag-name-filter cat -- --all`
3. Update `.gitignore` to prevent future commits

## MCP Servers

### Supermemory

Provides persistent memory across sessions.

- Get API key: https://supermemory.ai
- Documentation: https://docs.supermemory.ai

### Letta (Sim-World Memory)

Local/remote memory server for sim-world project context.

- Default URL: `http://localhost:8283`
- See: `docs/MCP_SERVER.md` for setup
