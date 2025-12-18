using System.ComponentModel;
using System.Globalization;
using SimWorld.Console.Command.Infrastructure;
using SimWorld.Events.Versioning;
using Spectre.Console;
using Spectre.Console.Cli;

namespace SimWorld.Console.Command.Commands;

public sealed class MigrateCommandSettings : CommandSettings
{
    [CommandArgument(0, "<WORLD_ID>")]
    [Description("The world ID to migrate")]
    public string WorldId { get; set; } = string.Empty;

    [CommandOption("-d|--directory <PATH>")]
    [Description("Directory containing schema files (default: ./schemas)")]
    public string SchemasDirectory { get; set; } = "schemas";

    [CommandOption("--dry-run")]
    [Description("Preview migration without making changes")]
    public bool DryRun { get; set; }

    [CommandOption("--from <VERSION>")]
    [Description("Source version (e.g., 1.0.0)")]
    public string? FromVersion { get; set; }

    [CommandOption("--to <VERSION>")]
    [Description("Target version (e.g., 2.0.0)")]
    public string? ToVersion { get; set; }

    [CommandOption("-m|--metadata <PATH>")]
    [Description("Path to world metadata file")]
    public string? MetadataPath { get; set; }
}

/// <summary>
/// Migrates a world to the latest schema versions.
/// </summary>
public sealed class MigrateCommand : Command<MigrateCommandSettings>
{
    public override int Execute(CommandContext context, MigrateCommandSettings settings)
    {
        using var cliContext = new CliContext();

        // Load schemas
        if (!Directory.Exists(settings.SchemasDirectory))
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Schema directory not found: {settings.SchemasDirectory}");
            return 1;
        }

        cliContext.EnsureSchemasLoaded(settings.SchemasDirectory);

        AnsiConsole.MarkupLine($"[bold]Migration for World:[/] {settings.WorldId}");

        if (settings.DryRun)
        {
            AnsiConsole.MarkupLine("[yellow]Running in dry-run mode - no changes will be made[/]");
        }

        // Load world metadata
        WorldMetadata? metadata = null;
        if (!string.IsNullOrEmpty(settings.MetadataPath))
        {
            metadata = LoadMetadataFromFile(settings.MetadataPath);
            if (metadata == null)
            {
                return 1;
            }
        }
        else
        {
            // Create simulated metadata for demo purposes
            metadata = CreateSimulatedMetadata(settings.WorldId, cliContext.Registry);
            AnsiConsole.MarkupLine("[dim]Note: Using simulated metadata (no metadata file provided)[/]");
        }

        // Analyze required migrations
        var migrations = AnalyzeMigrations(metadata, cliContext.Registry);

        if (migrations.Count == 0)
        {
            AnsiConsole.MarkupLine("\n[green]✓ World is already at the latest schema versions.[/]");
            return 0;
        }

        // Display migration plan
        DisplayMigrationPlan(migrations, cliContext.Registry);

        if (settings.DryRun)
        {
            AnsiConsole.MarkupLine("\n[yellow]Dry run complete. Run without --dry-run to execute migration.[/]");
            return 0;
        }

        // Execute migrations (in a real implementation, this would apply migrations)
        AnsiConsole.MarkupLine("\n[yellow]Note:[/] Actual migration execution requires database connection.");
        AnsiConsole.MarkupLine("Use the programmatic API with WorldMigrationService for full functionality.");

        return 0;
    }

    private WorldMetadata? LoadMetadataFromFile(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            var metadata = System.Text.Json.JsonSerializer.Deserialize<WorldMetadata>(json);
            return metadata;
        }
        catch (System.IO.IOException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Failed to load metadata: {ex.Message}");
            return null;
        }
        catch (UnauthorizedAccessException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Failed to load metadata: {ex.Message}");
            return null;
        }
        catch (System.Text.Json.JsonException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Failed to load metadata: {ex.Message}");
            return null;
        }
    }

    private WorldMetadata CreateSimulatedMetadata(string worldId, EventSchemaRegistry registry)
    {
        // Create metadata with "old" versions for demonstration
        var eventSchemaVersions = new Dictionary<string, int>();
        var entitySchemaVersions = new Dictionary<string, int>();

        foreach (var eventType in registry.GetEventTypes())
        {
            // Assume world is at version 1 for all event types
            eventSchemaVersions[eventType] = 1;
        }

        return new WorldMetadata
        {
            WorldId = worldId,
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = eventSchemaVersions,
            EntitySchemaVersions = entitySchemaVersions,
            MigrationHistory = new List<MigrationRecord>()
        };
    }

    private List<MigrationPlan> AnalyzeMigrations(WorldMetadata metadata, EventSchemaRegistry registry)
    {
        var plans = new List<MigrationPlan>();

        foreach (var (eventType, currentVersion) in metadata.EventSchemaVersions)
        {
            var latestVersion = registry.GetLatestVersion(eventType);

            if (currentVersion < latestVersion)
            {
                plans.Add(new MigrationPlan
                {
                    EventType = eventType,
                    FromVersion = currentVersion,
                    ToVersion = latestVersion,
                    Steps = BuildMigrationSteps(eventType, currentVersion, latestVersion, registry)
                });
            }
        }

        return plans;
    }

    private List<MigrationStep> BuildMigrationSteps(string eventType, int from, int to, EventSchemaRegistry registry)
    {
        var steps = new List<MigrationStep>();

        for (int v = from; v < to; v++)
        {
            var targetSchema = registry.GetSchema(eventType, v + 1);
            steps.Add(new MigrationStep
            {
                FromVersion = v,
                ToVersion = v + 1,
                Severity = targetSchema?.Severity ?? SchemaChangeSeverity.NonBreaking
            });
        }

        return steps;
    }

    private void DisplayMigrationPlan(List<MigrationPlan> migrations, EventSchemaRegistry registry)
    {
        AnsiConsole.MarkupLine($"\n[bold]Migration Plan[/] ({migrations.Count} event type(s) to migrate):");

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Event Type")
            .AddColumn("From")
            .AddColumn("To")
            .AddColumn("Steps")
            .AddColumn("Max Severity");

        foreach (var plan in migrations)
        {
            var maxSeverity = plan.Steps.Any()
                ? plan.Steps.Max(s => s.Severity)
                : SchemaChangeSeverity.NonBreaking;

            var severityDisplay = maxSeverity switch
            {
                SchemaChangeSeverity.NonBreaking => "[green]NonBreaking[/]",
                SchemaChangeSeverity.MigrationRecommended => "[yellow]Recommended[/]",
                SchemaChangeSeverity.MigrationRequired => "[red]Required[/]",
                _ => maxSeverity.ToString()
            };

            table.AddRow(
                plan.EventType,
                $"v{plan.FromVersion}",
                $"v{plan.ToVersion}",
                plan.Steps.Count.ToString(CultureInfo.InvariantCulture),
                severityDisplay);
        }

        AnsiConsole.Write(table);

        // Show detailed steps for breaking changes
        var breakingMigrations = migrations
            .Where(m => m.Steps.Any(s => s.Severity == SchemaChangeSeverity.MigrationRequired))
            .ToList();

        if (breakingMigrations.Any())
        {
            AnsiConsole.MarkupLine("\n[red bold]Breaking Changes:[/]");
            foreach (var plan in breakingMigrations)
            {
                AnsiConsole.MarkupLine($"\n  [bold]{plan.EventType}[/]:");
                foreach (var step in plan.Steps.Where(s => s.Severity == SchemaChangeSeverity.MigrationRequired))
                {
                    AnsiConsole.MarkupLine($"    v{step.FromVersion} → v{step.ToVersion}: [red]Migration required[/]");
                }
            }
        }
    }

    private class MigrationPlan
    {
        public string EventType { get; set; } = string.Empty;
        public int FromVersion { get; set; }
        public int ToVersion { get; set; }
        public List<MigrationStep> Steps { get; set; } = new();
    }

    private class MigrationStep
    {
        public int FromVersion { get; set; }
        public int ToVersion { get; set; }
        public SchemaChangeSeverity Severity { get; set; }
    }
}
