# Deployment Workflow

This guide explains the complete workflow for developing on Windows and deploying to Mac Mini.

## Overview

```
┌─────────────────────────────────────────────────────────┐
│ Windows Development Workflow                            │
└─────────────────────────────────────────────────────────┘
    1. Code changes
    2. Test locally (optional)
    3. git add, commit, push
           │
           ▼
    ┌──────────────────┐
    │  GitHub/GitLab   │ (or any git remote)
    │   Repository     │
    └──────────────────┘
           │
           ▼
┌─────────────────────────────────────────────────────────┐
│ Mac Mini Deployment                                     │
└─────────────────────────────────────────────────────────┘
    1. git pull
    2. task deploy
    3. Services running on Tailscale network
           │
           ▼
    ┌──────────────────────────────────────────┐
    │ Windows accesses via Tailscale          │
    │ - http://juis-mac-mini:8529 (ArangoDB)  │
    │ - http://juis-mac-mini:8283 (Letta)     │
    │ - postgresql://juis-mac-mini:5432/...   │
    └──────────────────────────────────────────┘
```

## Prerequisites

### On Windows

- Git configured with remote repository
- Task (go-task) installed: https://taskfile.dev/installation/
- SSH access to Mac Mini (optional, for remote commands)

### On Mac Mini

- Git repository cloned
- Docker and Docker Compose installed
- Task (go-task) installed
- `.env` file configured with OPENAI_API_KEY

## Workflow Options

### Option 1: Manual Workflow (Basic)

**On Windows:**

```bash
# 1. Make changes, test locally
# 2. Commit and push
git add .
git commit -m "Add new feature"
git push
```

**On Mac Mini:**

```bash
# 3. Pull latest changes
cd /path/to/sim-world
git pull

# 4. Deploy services
task deploy
```

### Option 2: Task Commands (Recommended)

**On Windows:**

```bash
# Commit and push with guided prompts
task git:push
```

This will:

- Stage all changes
- Show status
- Prompt for commit message
- Push to origin
- Remind you to deploy on Mac Mini

**On Mac Mini:**

```bash
# Pull and deploy in one command
task git:pull
task deploy
```

### Option 3: Remote Deployment (Advanced)

**From Windows, deploy directly to Mac Mini via SSH:**

First, update `Taskfile.yml` with your Mac Mini path:

```yaml
vars:
  MAC_MINI_HOST: juis-mac-mini
  REPO_PATH: /Users/yourname/sim-world # <-- UPDATE THIS
```

Then:

```bash
# Deploy remotely (from Windows)
task remote:deploy
```

This will:

1. SSH to Mac Mini
2. Pull latest changes
3. Deploy services
4. Return status

Other remote commands:

```bash
# Check service status
task remote:status

# View logs
task remote:logs

# Restart services
task remote:restart
```

## Common Tasks

### On Mac Mini

```bash
# Full deployment (recommended)
task deploy

# Check environment before deploying
task deploy:check-env

# Just pull latest Docker images
task deploy:pull-images

# Start/restart services
task deploy:up
task deploy:restart

# Stop services (keeps data)
task deploy:down

# Check what's running
task setup:docker:status

# View logs
task setup:docker:logs

# DANGER: Remove all data
task deploy:reset
```

### On Windows

```bash
# Push to Git
task git:push

# Remote management
task remote:deploy
task remote:status
task remote:logs
task remote:restart
```

## Initial Setup Checklist

### One-Time Setup on Mac Mini

1. **Clone repository:**

   ```bash
   cd ~  # or wherever you want
   git clone https://github.com/your-org/sim-world.git
   cd sim-world
   ```

2. **Configure environment:**

   ```bash
   cp .env.example .env
   nano .env  # or vim, etc.
   # Add your OPENAI_API_KEY=sk-proj-...
   ```

3. **Verify setup:**

   ```bash
   task setup:env
   ```

   Should show: ✅ .env file found, ✅ OPENAI_API_KEY appears to be set

4. **First deployment:**

   ```bash
   task deploy
   ```

5. **Verify from Windows:**
   ```bash
   # Test connectivity
   curl http://juis-mac-mini:8529/_api/version
   curl http://juis-mac-mini:8283/v1/health
   ```

### One-Time Setup for Remote Deployment (Optional)

**On Windows, set up SSH key authentication:**

1. Generate SSH key (if you don't have one):

   ```bash
   ssh-keygen -t ed25519 -C "your_email@example.com"
   ```

2. Copy key to Mac Mini:

   ```bash
   ssh-copy-id your-username@juis-mac-mini
   ```

3. Test SSH:

   ```bash
   ssh juis-mac-mini "echo 'SSH works!'"
   ```

4. Update `Taskfile.yml` with correct `REPO_PATH`

## Typical Development Cycle

### Scenario: Adding a New Feature

**Day 1: Setup**

```bash
# On Windows
git checkout -b feature/new-language-generator
# ... code changes ...

task git:push
```

**Day 2: Continue Development**

```bash
# On Windows
# ... more code changes ...
task git:push

# On Mac Mini (or use task remote:deploy from Windows)
task git:pull
task deploy
```

**Day 3: Testing**

```bash
# On Windows - test against Mac Mini services
dotnet run --project project/hosts/SimWorld.Api

# If you need to check logs on Mac Mini
task remote:logs

# If service needs restart
task remote:restart
```

## PostgreSQL + PostGIS for Tile Storage

The Mac Mini now runs **PostgreSQL with PostGIS** instead of plain PostgreSQL. This enables:

### What's Different

1. **PostGIS Extension**: Spatial database capabilities
2. **Tiles Database**: Separate database for map tile caching
3. **Raster Support**: Can store raster tiles directly

### Schema

The `tiles` database has:

```sql
-- Tile storage table
map_tiles (
    zoom_level INTEGER,
    tile_column INTEGER,
    tile_row INTEGER,
    tile_data BYTEA,  -- PNG/JPG tile binary data
    ...
)

-- Metadata
tile_metadata (
    name TEXT,
    value TEXT
)
```

### Connecting from .NET

```csharp
// Connection string for tiles database
var connString = "Host=juis-mac-mini;Database=tiles;Username=letta;Password=letta_dev";

using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

// Enable PostGIS
await conn.ExecuteAsync("SELECT PostGIS_Version()");
```

### BruTile Integration

Create a custom PostgreSQL tile cache provider:

```csharp
public class PostgresTileCache : IPersistentCache<byte[]>
{
    private readonly NpgsqlConnection _connection;

    public void Add(TileIndex index, byte[] tile)
    {
        // INSERT INTO map_tiles (zoom_level, tile_column, tile_row, tile_data)
        // VALUES (@zoom, @col, @row, @data)
        // ON CONFLICT (zoom_level, tile_column, tile_row)
        // DO UPDATE SET tile_data = @data, updated_at = NOW()
    }

    public byte[] Find(TileIndex index)
    {
        // SELECT tile_data FROM map_tiles
        // WHERE zoom_level = @zoom AND tile_column = @col AND tile_row = @row
    }
}
```

Then use with BruTile:

```csharp
var tileSource = new YourCustomTileSource(...);
var cache = new PostgresTileCache("Host=juis-mac-mini;...");
var cachedSource = new TileSource(tileSource, cache);
```

## Monitoring & Debugging

### Check Service Health

**From Windows:**

```powershell
# Quick health check
curl http://juis-mac-mini:8529/_api/version
curl http://juis-mac-mini:8283/v1/health

# Or comprehensive check
task remote:status
```

**From Mac Mini:**

```bash
task setup:docker:status
```

Expected output:

```
NAME                  IMAGE                         STATUS
simworld-arangodb     arangodb:latest              Up (healthy)
simworld-postgres     postgis/postgis:16-3.4       Up (healthy)
simworld-letta        lettaai/letta:latest         Up
```

### View Logs

**From Windows:**

```bash
task remote:logs
```

**From Mac Mini:**

```bash
# All services
task setup:docker:logs

# Specific service
docker compose logs -f letta
docker compose logs -f postgres
docker compose logs -f arangodb
```

### Common Issues

#### Service won't start

```bash
# Check logs
task setup:docker:logs

# Check port conflicts
lsof -i :8529
lsof -i :8283
lsof -i :5432

# Restart problematic service
docker compose restart [service-name]
```

#### Can't connect from Windows

```bash
# Test Tailscale
tailscale status

# Test connectivity
ping juis-mac-mini
telnet juis-mac-mini 8529

# Check Mac Mini firewall
# System Preferences → Security & Privacy → Firewall
```

#### PostGIS not initialized

```bash
# Check if init script ran
docker compose logs postgres | grep -i postgis

# Manually initialize if needed
docker exec -it simworld-postgres psql -U letta -d tiles -c "CREATE EXTENSION IF NOT EXISTS postgis;"
```

## Backup & Restore

### Backup Before Major Changes

```bash
# On Mac Mini
cd /path/to/sim-world

# Backup all data
./scripts/backup-all.sh  # (create this script)

# Or manually:
docker exec simworld-postgres pg_dumpall -U letta > backup-$(date +%Y%m%d).sql
docker exec simworld-arangodb arangodump --server.password simworld_dev --output-directory /backup
```

### Restore

```bash
# Restore PostgreSQL
cat backup-20251201.sql | docker exec -i simworld-postgres psql -U letta

# Restore ArangoDB
docker exec simworld-arangodb arangorestore --server.password simworld_dev --input-directory /backup
```

## Security Notes

### Development vs Production

**Current setup is for DEVELOPMENT only:**

- ❌ Weak passwords (`simworld_dev`, `letta_dev`)
- ❌ Root access enabled
- ❌ No TLS/SSL
- ❌ No authentication on Letta
- ❌ Ports exposed to Tailscale network

**For production, you would need:**

- ✅ Strong, unique passwords
- ✅ TLS certificates
- ✅ Authentication on all services
- ✅ Firewall rules
- ✅ Regular backups
- ✅ Monitoring/alerting

### Tailscale Security

Your services are currently accessible to anyone on your Tailscale network. To restrict:

1. **Use Tailscale ACLs** to limit which devices can access Mac Mini ports
2. **Add authentication** to Letta (see Letta docs)
3. **Use environment-specific passwords** (not committed to git)

## Next Steps

1. ✅ Set up Mac Mini with `.env` file
2. ✅ Run initial `task deploy`
3. ✅ Verify services from Windows
4. ⏭️ Create initial ArangoDB collections
5. ⏭️ Set up Letta agent for project context
6. ⏭️ Implement BruTile PostgreSQL cache provider
7. ⏭️ Start developing sim-world features

## Additional Resources

- [Infrastructure Setup Guide](INFRASTRUCTURE_SETUP.md)
- [Quick Reference](QUICK_REFERENCE.md)
- [Taskfile Documentation](https://taskfile.dev/)
- [Docker Compose Documentation](https://docs.docker.com/compose/)
- [Tailscale Documentation](https://tailscale.com/kb/)
