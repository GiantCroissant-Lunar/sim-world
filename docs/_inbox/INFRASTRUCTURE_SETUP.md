# Infrastructure Setup Guide

This guide explains how to set up the sim-world development infrastructure on your Mac Mini M4, accessible from Windows via Tailscale.

## Architecture Overview

```
┌─────────────────────────────────────────────────────────┐
│ Windows Development Machine (100.100.85.61)            │
│                                                         │
│  - .NET 9 Development                                  │
│  - Code Editor                                         │
│  - Connects to Mac Mini services via Tailscale        │
└─────────────────────────────────────────────────────────┘
                           │
                    Tailscale Network
                           │
┌─────────────────────────────────────────────────────────┐
│ Mac Mini M4 (juis-mac-mini, 100.79.159.89)            │
│                                                         │
│  ┌──────────────┐  ┌──────────────┐  ┌─────────────┐ │
│  │  ArangoDB    │  │  PostgreSQL  │  │   Letta     │ │
│  │  :8529       │  │  :5432       │  │   :8283     │ │
│  │              │  │              │  │             │ │
│  │  Graph DB    │  │  Letta       │  │  Memory     │ │
│  │  for World   │  │  Memory      │  │  Manager    │ │
│  │  Data        │  │  Storage     │  │             │ │
│  └──────────────┘  └──────────────┘  └─────────────┘ │
│                                                         │
│              Docker Compose Network                     │
└─────────────────────────────────────────────────────────┘
```

## Services

### 1. ArangoDB (Port 8529)

- **Purpose**: Graph database for world simulation data
- **Version**: 3.11.x (Minimum supported)
- **Use Cases**:
  - Species evolution trees
  - Language etymology chains
  - Terrain relationships
  - Hash-chained event log
- **Access**: `http://100.79.159.89:8529` or `http://juis-mac-mini:8529`
- **Credentials**: root / simworld_dev

### 2. PostgreSQL (Port 5432)

- **Purpose**: Backend database for Letta's agent memory
- **Connection**: `postgresql://letta:letta_dev@100.79.159.89:5432/letta`
- **Note**: Primarily used internally by Letta

### 3. Letta (Port 8283)

- **Purpose**: AI agent memory and context management
- **Use Cases**:
  - Maintain long-term conversation context about sim-world project
  - Remember design decisions and architecture choices
  - Query project history and decisions
  - Prevent context loss during long development sessions
- **API**: `http://100.79.159.89:8283` or `http://juis-mac-mini:8283`
- **Embedding Model**: OpenAI text-embedding-3-small ($0.02/1M tokens)

## Prerequisites

### On Mac Mini

- Docker Desktop for Mac (or Docker Engine + Docker Compose)
- Tailscale installed and connected

### On Windows

- Tailscale installed and connected
- .NET 9 SDK
- Your preferred IDE/editor

## Setup Steps

### 1. Verify Tailscale Connection

On both machines, check connectivity:

```bash
tailscale status
```

You should see both machines listed:

```
100.100.85.61  desktop-uetcmbk  apprentice@  windows  -
100.79.159.89  juis-mac-mini    apprentice@  macOS    -
```

Test connectivity from Windows:

```bash
ping juis-mac-mini
# or
ping 100.79.159.89
```

### 2. Configure Environment Variables (Mac Mini)

On the Mac Mini, navigate to the sim-world directory and create `.env` file:

```bash
cd /path/to/sim-world
cp .env.example .env
```

Edit `.env` and add your OpenAI API key:

```bash
OPENAI_API_KEY=sk-proj-...your-actual-key...
```

**Getting an OpenAI API Key:**

1. Go to https://platform.openai.com/api-keys
2. Sign in or create account
3. Click "Create new secret key"
4. Copy the key immediately (you won't see it again)

**Cost Estimate:**

- text-embedding-3-small: $0.02 per 1M tokens (Standard), $0.01 per 1M tokens (Batch)
- Example: 10,000 documents × 500 tokens = $0.10 on Standard tier

### 3. Start Services (Mac Mini)

```bash
cd /path/to/sim-world
docker compose up -d
```

This will:

1. Pull necessary Docker images (first time only)
2. Create volumes for persistent data
3. Start all three services
4. Set up health checks

**Verify services are running:**

```bash
docker compose ps
```

Expected output:

```
NAME                  IMAGE                      STATUS
simworld-arangodb     arangodb:latest           Up (healthy)
simworld-postgres     postgres:16-alpine        Up (healthy)
simworld-letta        lettaai/letta:latest      Up
```

**View logs:**

```bash
# All services
docker compose logs -f

# Specific service
docker compose logs -f letta
```

### 4. Verify Access from Windows

#### Test ArangoDB

Open browser on Windows:

```
http://juis-mac-mini:8529
```

You should see the ArangoDB web interface. Login with:

- Username: `root`
- Password: `simworld_dev`

#### Test Letta API

```powershell
# PowerShell
Invoke-WebRequest -Uri "http://juis-mac-mini:8283/v1/health"

# Or use curl (if installed)
curl http://juis-mac-mini:8283/v1/health
```

Expected response: Status 200 OK

#### Test PostgreSQL (optional)

Using a database client (pgAdmin, DBeaver, etc.):

```
Host: juis-mac-mini (or 100.79.159.89)
Port: 5432
Database: letta
Username: letta
Password: letta_dev
```

## Using Letta for Context Management

### What Letta Does for You

Letta is an AI agent platform with **persistent memory**. Unlike standard chat sessions that forget everything when you close the window, Letta:

1. **Remembers Conversations**: All interactions are stored with context
2. **Self-Editing Memory**: Agents can update their own memory when corrected
3. **Queryable History**: Ask "What did we decide about canonical time?"
4. **Cross-Session Context**: Resume work without re-explaining the project

### Example Usage

When working on sim-world:

- Tell Letta about design decisions you make
- Ask Letta to remind you why certain architecture choices were made
- Have Letta track TODOs and implementation status
- Query Letta about RFCs and design patterns in use

### Connecting to Letta

**Option 1: Letta CLI (on Mac Mini or Windows)**

```bash
pip install letta
letta configure --endpoint http://juis-mac-mini:8283
letta run
```

**Option 2: Python SDK**

```python
from letta import create_client

client = create_client(base_url="http://juis-mac-mini:8283")
agent = client.create_agent(
    name="simworld-dev-assistant",
    memory_blocks=[
        {"label": "project", "value": "sim-world: Traceable procedural world simulation"},
        {"label": "context", "value": "Working on hash-chained event sourcing system"}
    ]
)

response = client.send_message(
    agent_id=agent.id,
    message="Remind me about our canonical time vs calendar time design"
)
print(response.messages[-1])
```

**Option 3: REST API**

```bash
curl -X POST http://juis-mac-mini:8283/v1/agents \
  -H "Content-Type: application/json" \
  -d '{
    "name": "simworld-dev",
    "memory_blocks": [...]
  }'
```

## Maintenance

### Stopping Services (Mac Mini)

```bash
cd /path/to/sim-world
docker compose down
```

### Stopping and Removing All Data

```bash
docker compose down -v  # Warning: Deletes all databases!
```

### Updating Services

```bash
docker compose pull    # Get latest images
docker compose up -d   # Recreate containers
```

### Backing Up Data

Volumes are persisted in Docker named volumes:

- `simworld_arangodb_data` - World simulation data
- `simworld_postgres_data` - Letta memory database
- `simworld_letta_data` - Letta configuration

**Backup example:**

```bash
# Backup ArangoDB
docker exec simworld-arangodb arangodump \
  --server.password simworld_dev \
  --output-directory /backup

# Backup PostgreSQL
docker exec simworld-postgres pg_dump -U letta letta > letta_backup.sql
```

## Troubleshooting

### Can't Connect from Windows

1. **Check Tailscale**:

   ```bash
   tailscale status
   ```

   Both machines should show "online"

2. **Test network connectivity**:

   ```bash
   ping juis-mac-mini
   telnet juis-mac-mini 8529
   ```

3. **Check Mac Mini firewall**:
   System Preferences → Security & Privacy → Firewall
   Ensure Docker is allowed

### Letta Service Won't Start

1. **Check logs**:

   ```bash
   docker compose logs letta
   ```

2. **Verify OpenAI API key**:

   ```bash
   # Check .env file exists and has valid key
   cat .env
   ```

3. **Check PostgreSQL is healthy**:
   ```bash
   docker compose ps postgres
   ```
   Should show "Up (healthy)"

### ArangoDB Not Accessible

1. **Check service status**:

   ```bash
   docker compose ps arangodb
   ```

2. **Check logs**:

   ```bash
   docker compose logs arangodb
   ```

3. **Verify port not in use**:
   ```bash
   lsof -i :8529
   ```

## Cost Optimization

### OpenAI Embedding Costs

Letta uses OpenAI's `text-embedding-3-small` model:

- **Pricing**: $0.02 per 1M tokens (Standard tier)
- **Batch API**: $0.01 per 1M tokens (50% cheaper for async operations)

**Typical usage patterns**:

- Storing conversation context: ~500 tokens per message
- Querying memory: ~100 tokens per query
- 1000 messages stored + 500 queries = ~550K tokens ≈ **$0.01**

### Reducing Costs

1. **Use Batch API** (if Letta supports it): 50% cost reduction
2. **Local embeddings** (future): Switch to open-source models like:
   - sentence-transformers (free, runs locally)
   - Ollama with nomic-embed-text (free)
3. **Periodic cleanup**: Archive old conversations

## Integration with Sim-World Development

### .NET Connection Strings

Add to your `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "ArangoDB": "Server=http://juis-mac-mini:8529;Database=simworld;User=root;Password=simworld_dev",
    "Letta": "http://juis-mac-mini:8283"
  }
}
```

### Example C# Usage

```csharp
// ArangoDB connection
var arango = new ArangoClient("http://juis-mac-mini:8529");
await arango.AuthenticateAsync("root", "simworld_dev");
var db = await arango.DatabaseAsync("simworld");

// Letta API (via HttpClient)
using var client = new HttpClient { BaseAddress = new Uri("http://juis-mac-mini:8283") };
var response = await client.GetAsync("/v1/agents");
```

## ArangoDB Compatibility Matrix

### Minimum Supported Version

- **Version**: 3.11.x
- **Tested on**: ArangoDB 3.11 (as pinned in `docker-compose.yml`)

### Feature Requirements

Sim-World relies only on standard ArangoDB features:

- **Document collections** - Standard JSON document storage for `worlds` and `events`
- **AQL queries** - Standard AQL for filtering and querying events (by tick range, domain, entity)
- **Indexes** - Standard persistent indexes on:
  - `events.tick`
  - `events.domainLayer`
  - `events.eventType`
  - Compound index on `tick + domainLayer`

**No bleeding-edge features are required.** Other 3.x versions may work but are not actively tested.

### Version Pinning Rationale

The docker-compose configuration pins to `arangodb:3.11` (not `latest`) to ensure:

- **Reproducibility** - Same version across development and testing environments
- **Stability** - Avoid breaking changes from automatic upgrades
- **Debuggability** - Clear version for troubleshooting and issue reporting

If you need to test against a different ArangoDB version, update the `image:` tag in `docker-compose.yml` and document any compatibility issues discovered.

---

## Next Steps

1. ✅ Infrastructure running on Mac Mini
2. ⏭️ Create sim-world database in ArangoDB
3. ⏭️ Set up initial Letta agent for project context
4. ⏭️ Scaffold .NET solution structure
5. ⏭️ Implement event sourcing layer

See [Getting Started](../README.md#getting-started) for development workflow.
