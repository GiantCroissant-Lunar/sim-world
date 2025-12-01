# Pre-commit Hooks Setup

This document explains how to set up and use pre-commit hooks in the Sim-World project.

## Overview

Pre-commit hooks automatically run checks and formatting before each commit to ensure code quality and consistency. The configuration is defined in `.pre-commit-config.yaml`.

## Installation

### Prerequisites

- Python 3.8+ (for pre-commit framework)
- Node.js (for some hooks like Prettier)
- Docker (for Docker-related hooks)
- .NET SDK (for .NET-specific hooks)
- PowerShell (for PowerShell script validation)

### Install Pre-commit

```bash
# Install pre-commit globally
pip install pre-commit

# Or install in a virtual environment
python -m venv .venv
source .venv/bin/activate  # On Windows: .venv\Scripts\activate
pip install pre-commit
```

### Install Hooks

```bash
# Install all hooks defined in .pre-commit-config.yaml
pre-commit install

# Optional: Install pre-commit commit-msg hook
pre-commit install --hook-type commit-msg
```

## Available Hooks

### General Hooks

- **trailing-whitespace**: Removes trailing whitespace
- **end-of-file-fixer**: Ensures files end with newline
- **check-yaml**: Validates YAML syntax
- **check-json**: Validates JSON syntax
- **check-added-large-files**: Prevents large file commits (>10MB)
- **mixed-line-ending**: Ensures consistent line endings (LF)

### .NET Specific

- **dotnet-format**: Formats C# code according to .NET conventions
- **dotnet-build**: Validates that code builds successfully
- **dotnet-restore**: Ensures NuGet packages are restored

### Docker

- **hadolint-docker**: Lints Dockerfiles for best practices
- **docker-compose-validate**: Validates docker-compose.yml syntax

### PowerShell

- **powershell-syntax**: Validates PowerShell script syntax
- **shfmt**: Formats shell and PowerShell scripts

### JSON Schema

- **check-jsonschema**: Validates JSON schemas in `project/schemas/`

### Security

- **detect-secrets**: Scans for potential secrets and API keys

### Formatting

- **prettier**: Formats YAML, Markdown, JSON, and TOML files

## Usage

### Running Hooks Manually

```bash
# Run all hooks on all files
pre-commit run --all-files

# Run hooks on staged files only
pre-commit run

# Run specific hook
pre-commit run trailing-whitespace

# Skip hooks (not recommended)
git commit --no-verify
```

### Common Workflow

1. Make changes to your code
2. Stage your changes: `git add .`
3. Try to commit: `git commit -m "Your message"`
4. Pre-commit hooks will run automatically
5. If any hook fails, fix the issues and try again

## Hook Details

### .NET Hooks

The .NET hooks will:

- Format C# code using `dotnet format`
- Attempt to build the solution to catch compilation errors
- Restore NuGet packages when needed

**Note**: The first run may take longer as it downloads required packages.

### Docker Hooks

- **hadolint-docker**: Checks Dockerfiles for best practices
- **docker-compose-validate**: Ensures docker-compose.yml is valid

### Security Hooks

The `detect-secrets` hook:

- Scans for potential secrets, API keys, and sensitive data
- Uses `.secrets.baseline` to track known secrets
- Excludes `.env.example` files (which contain placeholder values)

**To update baseline after adding new secrets:**

```bash
detect-secrets scan --baseline .secrets.baseline
```

### JSON Schema Validation

Validates JSON schema files in `project/schemas/` to ensure they follow proper schema specification.

## Configuration

### Customizing Hooks

Edit `.pre-commit-config.yaml` to:

- Add/remove hooks
- Modify hook arguments
- Change file patterns
- Adjust exclusions

### Excluding Files

Add `exclude` patterns to skip files for specific hooks:

```yaml
- id: some-hook
  exclude: '^docs/.*\.md$' # Exclude Markdown files
```

### Hook Arguments

Modify hook behavior with arguments:

```yaml
- id: check-added-large-files
  args: ["--maxkb=5000"] # Change max file size to 5MB
```

## Troubleshooting

### Common Issues

1. **Hook not found**: Run `pre-commit install` to refresh hooks
2. **Permission denied**: Ensure executables have proper permissions
3. **Missing dependencies**: Install required tools (Node.js, Docker, etc.)
4. **Hook fails intermittently**: Check for network issues or resource limits

### Debugging

```bash
# Run with verbose output
pre-commit run --verbose

# Run specific hook with debug info
pre-commit run --all-files --hook-stage manual some-hook

# Check pre-commit version
pre-commit --version
```

### Bypassing Hooks (Emergency Only)

```bash
# Commit without running hooks (not recommended)
git commit --no-verify -m "Emergency commit"

# Skip specific hook
SKIP=dotnet-format git commit -m "Commit without formatting"
```

## Updating Hooks

Pre-commit hooks are version-pinned for consistency. To update:

```bash
# Auto-update all hooks to latest versions
pre-commit autoupdate

# Update specific hook
pre-commit autoupdate --repo https://github.com/pre-commit/pre-commit-hooks

# After updating, reinstall
pre-commit install
```

## CI/CD Integration

The pre-commit configuration includes CI settings for pre-commit.ci:

- Auto-fixes are enabled
- Weekly auto-updates scheduled
- PRs will be auto-fixed when possible

## Best Practices

1. **Commit frequently**: Small commits make hook failures easier to debug
2. **Read hook output**: Understand what each hook is checking for
3. **Don't bypass hooks**: They're there to maintain code quality
4. **Update regularly**: Keep hooks up-to-date for latest features and fixes
5. **Configure appropriately**: Adjust settings to match project needs

## Performance Tips

- Use `pre-commit run --all-files` sparingly (it's slow)
- Stage only files you've changed to speed up runs
- Consider using faster alternatives for very large projects
- Cache dependencies where possible

## Related Documentation

- [Pre-commit official documentation](https://pre-commit.com/)
- [Taskfile.yml](../Taskfile.yml) - Project task runner
- [Environment Setup](ENVIRONMENT_SETUP.md) - Development environment
- [Infrastructure Setup](INFRASTRUCTURE_SETUP.md) - Docker services setup
