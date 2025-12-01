# Quick Reference - Sim-World Infrastructure

## Service URLs (from Windows)

| Service            | URL                                                   | Credentials         |
| ------------------ | ----------------------------------------------------- | ------------------- |
| ArangoDB Web UI    | http://juis-mac-mini:8529                             | root / simworld_dev |
| Letta API          | http://juis-mac-mini:8283                             | (no auth in dev)    |
| PostgreSQL (Letta) | postgresql://letta:letta_dev@juis-mac-mini:5432/letta | -                   |
| PostgreSQL (Tiles) | postgresql://letta:letta_dev@juis-mac-mini:5432/tiles | -                   |

## Task Commands (Recommended Way)

### On Mac Mini

```bash
# Deploy (pull images + start services)
task deploy

# Check environment setup
task setup:env

# Service management
task setup:docker:status
task setup:docker:logs
task deploy:restart
task deploy:down

# Git workflow
task git:pull
```

### On Windows

```bash
# Git workflow
task git:push

# Remote deployment (via SSH)
task remote:deploy
task remote:status
task remote:logs
task remote:restart
```

## Mac Mini - Docker Commands (Manual)

```bash
cd /path/to/sim-world

# Start all services
docker compose up -d

# Stop all services
docker compose down

# View logs (all)
docker compose logs -f

# View logs (specific service)
docker compose logs -f letta
docker compose logs -f arangodb

# Check service status
docker compose ps

# Restart a service
docker compose restart letta

# Update services (pull latest images)
docker compose pull
docker compose up -d
```

## Windows - Connection Examples

### PowerShell - Test Connectivity

```powershell
# Test Tailscale connectivity
ping juis-mac-mini

# Test ArangoDB
Invoke-WebRequest -Uri "http://juis-mac-mini:8529/_api/version"

# Test Letta
Invoke-WebRequest -Uri "http://juis-mac-mini:8283/v1/health"
```

### C# - Connection Strings

```csharp
// appsettings.Development.json
{
  "ConnectionStrings": {
    "ArangoDB": "Server=http://juis-mac-mini:8529;Database=simworld;User=root;Password=simworld_dev",
    "Letta": "http://juis-mac-mini:8283"
  }
}
```

## Letta - Quick Start

### CLI (install once)

```bash
pip install letta

# Configure
letta configure --endpoint http://juis-mac-mini:8283

# Create agent
letta run
```

### Python SDK

```python
from letta import create_client

client = create_client(base_url="http://juis-mac-mini:8283")

# List agents
agents = client.list_agents()

# Send message
response = client.send_message(
    agent_id="agent-123",
    message="What were our design decisions about canonical time?"
)
```

## Cost Tracking

### OpenAI Embedding Costs

- Model: `text-embedding-3-small`
- Standard tier: **$0.02 per 1M tokens**
- Batch tier: **$0.01 per 1M tokens**

### Estimate Your Usage

```python
# Rough estimate:
# - 1 message stored = ~500 tokens
# - 1 memory query = ~100 tokens

messages = 1000
queries = 500

total_tokens = (messages * 500) + (queries * 100)  # 550,000 tokens
cost = (total_tokens / 1_000_000) * 0.02  # $0.011

print(f"Estimated cost: ${cost:.4f}")
```

## Troubleshooting

### Can't connect from Windows?

```bash
# 1. Check Tailscale
tailscale status

# 2. Ping Mac Mini
ping juis-mac-mini

# 3. Check if port is open (install telnet client first)
telnet juis-mac-mini 8529
```

### Service won't start on Mac Mini?

```bash
# Check what's wrong
docker compose logs [service-name]

# Check if port already in use
lsof -i :8529  # ArangoDB
lsof -i :8283  # Letta
lsof -i :5432  # PostgreSQL

# Restart specific service
docker compose restart [service-name]

# Full restart
docker compose down
docker compose up -d
```

### Letta returns errors?

```bash
# Check OpenAI API key is set
cat .env | grep OPENAI_API_KEY

# Check Letta logs
docker compose logs -f letta

# Restart Letta
docker compose restart letta
```

## Backup & Restore

### Backup ArangoDB

```bash
docker exec simworld-arangodb arangodump \
  --server.password simworld_dev \
  --output-directory /backup \
  --overwrite true

# Copy backup from container
docker cp simworld-arangodb:/backup ./arangodb-backup
```

### Backup PostgreSQL (Letta data)

```bash
docker exec simworld-postgres pg_dump -U letta letta > letta-backup-$(date +%Y%m%d).sql
```

### Restore PostgreSQL

```bash
cat letta-backup-20251201.sql | docker exec -i simworld-postgres psql -U letta letta
```

## PostgreSQL Databases

Two databases on port 5432:

| Database | Purpose                          | Access                                                |
| -------- | -------------------------------- | ----------------------------------------------------- |
| `letta`  | Letta agent memory storage       | postgresql://letta:letta_dev@juis-mac-mini:5432/letta |
| `tiles`  | BruTile map tile cache (PostGIS) | postgresql://letta:letta_dev@juis-mac-mini:5432/tiles |

### Query Tiles Database

```bash
# Via docker
docker exec -it simworld-postgres psql -U letta -d tiles

# From Windows (if psql installed)
psql -h juis-mac-mini -U letta -d tiles

# Example query
SELECT zoom_level, COUNT(*) FROM map_tiles GROUP BY zoom_level;
```

## Architecture Diagram

```
Windows (100.100.85.61)
    │
    │ Tailscale Network
    │
    ▼
Mac Mini (100.79.159.89)
    ├── ArangoDB :8529
    │   └── World simulation data (graph)
    │
    ├── PostgreSQL :5432 (PostGIS)
    │   ├── letta (Letta agent memory)
    │   └── tiles (BruTile tile cache)
    │
    └── Letta :8283
        └── AI context management
```

## Useful Links

- **Letta Docs**: https://docs.letta.com
- **ArangoDB Docs**: https://www.arangodb.com/docs/stable/
- **OpenAI Pricing**: https://openai.com/pricing
- **Tailscale Docs**: https://tailscale.com/kb/

## Environment Variables

Required in `.env` on Mac Mini:

```bash
OPENAI_API_KEY=sk-proj-...your-key...
```

Optional:

```bash
ANTHROPIC_API_KEY=sk-ant-...    # For Claude models in Letta
GEMINI_API_KEY=...              # For Gemini models in Letta
```

## Next Steps After Setup

1. Create sim-world database in ArangoDB
2. Set up initial collections (events, species, languages)
3. Create Letta agent for project context
4. Scaffold .NET solution
5. Start implementing event sourcing

See [INFRASTRUCTURE_SETUP.md](INFRASTRUCTURE_SETUP.md) for detailed guides.
