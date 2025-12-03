# Sim-World Development Environment

## Infrastructure Setup

### ArangoDB (Mac Mini via Tailscale)

Since Docker doesn't run on your Windows machine, ArangoDB runs on your Mac Mini and is accessed via Tailscale.

#### Mac Mini Setup (one-time)

```bash
# SSH to Mac Mini (or run locally)
ssh juis-mac-mini  # or use Tailscale IP: 100.79.159.89

# Clone/copy the docker-compose.yml to Mac Mini
cd ~/sim-world  # or wherever you want
# Copy docker-compose.yml from Windows

# Start ArangoDB
docker compose up -d

# Verify it's running
docker ps
curl http://localhost:8529/_api/version
```

#### Windows Connection

ArangoDB is accessible at:

- **Tailscale IP**: `http://100.79.159.89:8529`
- **MagicDNS**: `http://juis-mac-mini:8529`

Test connectivity:

```powershell
# From Windows
curl http://100.79.159.89:8529/_api/version
# or
curl http://juis-mac-mini:8529/_api/version
```

#### ArangoDB Web UI

Open in browser: `http://100.79.159.89:8529`

- Username: `root`
- Password: `simworld_dev` # pragma: allowlist secret

### Configuration

Create `appsettings.Development.json` in your API project:

```json
{
  "ArangoDB": {
    "Url": "http://100.79.159.89:8529",
    "Database": "simworld",
    "Username": "root",
    "Password": "simworld_dev" // pragma: allowlist secret
  }
}
```

Or use environment variables:

```powershell
$env:ARANGODB_URL = "http://100.79.159.89:8529"
$env:ARANGODB_DATABASE = "simworld"
$env:ARANGODB_USERNAME = "root"
$env:ARANGODB_PASSWORD = "simworld_dev"  # pragma: allowlist secret
```

## Development Workflow

### Windows (Development)

- Write code in VS Code
- Run .NET build/test locally
- Connect to ArangoDB on Mac Mini

### Mac Mini (Infrastructure)

- Runs ArangoDB in Docker
- Always-on via `restart: unless-stopped`
- Accessible via Tailscale from anywhere

## Troubleshooting

### Can't connect to ArangoDB

1. Check Tailscale is running:

   ```powershell
   tailscale status
   ```

2. Verify Mac Mini is online:

   ```powershell
   ping 100.79.159.89
   ```

3. Check Docker is running on Mac:

   ```bash
   ssh juis-mac-mini "docker ps"
   ```

4. Check ArangoDB container:
   ```bash
   ssh juis-mac-mini "docker logs simworld-arangodb"
   ```

### Restart ArangoDB

```bash
ssh juis-mac-mini "cd ~/sim-world && docker compose restart"
```

### Reset ArangoDB (delete all data)

```bash
ssh juis-mac-mini "cd ~/sim-world && docker compose down -v && docker compose up -d"
```
