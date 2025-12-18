using System.ComponentModel;
using SimWorld.Console.Command.Infrastructure;
using SimWorld.Events.Versioning;
using Spectre.Console;
using Spectre.Console.Cli;

namespace SimWorld.Console.Command.Commands;

public sealed class CheckCompatibilityCommandSettings : CommandSettings
{
    [CommandArgument(0, "<WORLD_ID>")]
    [Description("The world ID to check")]
    public string WorldId { get; set; } = string.Empty;

    [CommandOption("-d|--directory <PATH>")]
    [Description("Directory containing schema files (default: ./schemas)")]
    public string SchemasDirectory { get; set; } = "schemas";

    [CommandOption("-m|--metadata <PATH>")]
    [Description("Path to world metadata file")]
    public string? MetadataPath { get; set; }

    [CommandOption("--app-version <VERSION>")]
    [Description("Application version to check against (default: current)")]
    public string? AppVersion { get; set; }
}

/// <summary>
/// Checks world compatibility with current application version.
/// </summary>
public sealed class CheckCompatibilityCommand : Command<CheckCompatibilityCommandSettings>
{
    public override int Execute(CommandContext context, CheckCompatibilityCommandSettings settings)
    {
        using var cliContext = new CliContext();

        // Load schemas
        if (!Directory.Exists(settings.SchemasDirectory))
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Schema directory not found: {settings.SchemasDirectory}");
            return 1;
        }

        cliContext.EnsureSchemasLoaded(settings.SchemasDirectory);

        var appVersion = settings.AppVersion ?? "1.0.0";
        var checker = cliContext.CreateCompatibilityChecker(appVersion);

        AnsiConsole.MarkupLine($"[bold]Compatibility Check[/]");
        AnsiConsole.MarkupLine($"  World: {settings.WorldId}");
        AnsiConsole.MarkupLine($"  App Version: {appVersion}");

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
            // Create simulated metadata for demo
            metadata = CreateSimulatedMetadata(settings.WorldId, cliContext.Registry);
            AnsiConsole.MarkupLine("[dim]Note: Using simulated metadata (no metadata file provided)[/]");
        }

        // Check compatibility
        var result = checker.CheckCompatibility(metadata);

        // Display result
        AnsiConsole.WriteLine();
        DisplayCompatibilityResult(result, metadata, cliContext.Registry);

        return result.Compatibility == Compatibility.Incompatible ? 1 : 0;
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
        var eventSchemaVersions = new Dictionary<string, int>();
        var entitySchemaVersions = new Dictionary<string, int>();

        foreach (var eventType in registry.GetEventTypes())
        {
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

    private void DisplayCompatibilityResult(CompatibilityResult result, WorldMetadata metadata, EventSchemaRegistry registry)
    {
        var statusColor = result.Compatibility switch
        {
            Compatibility.FullyCompatible => "green",
            Compatibility.MigrationRequired => "yellow",
            Compatibility.Incompatible => "red",
            _ => "white"
        };

        var statusText = result.Compatibility switch
        {
            Compatibility.FullyCompatible => "✓ Fully Compatible",
            Compatibility.MigrationRequired => "⚠ Migration Required",
            Compatibility.Incompatible => "✗ Incompatible",
            _ => result.Compatibility.ToString()
        };

        AnsiConsole.MarkupLine($"[{statusColor} bold]{statusText}[/]");

        if (result.Compatibility == Compatibility.FullyCompatible)
        {
            AnsiConsole.MarkupLine("\nThe world can be loaded without any migration.");
            return;
        }

        // Show details
        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Event Type")
            .AddColumn("World Version")
            .AddColumn("Latest Version")
            .AddColumn("Status");

        foreach (var (eventType, worldVersion) in metadata.EventSchemaVersions)
        {
            var latestVersion = registry.GetLatestVersion(eventType);
            var status = worldVersion >= latestVersion
                ? "[green]OK[/]"
                : DetermineSchemaStatus(eventType, worldVersion, latestVersion, registry);

            table.AddRow(
                eventType,
                $"v{worldVersion}",
                $"v{latestVersion}",
                status);
        }

        AnsiConsole.Write(table);

        // Show recommendations
        if (result.Compatibility == Compatibility.MigrationRequired)
        {
            AnsiConsole.MarkupLine("\n[yellow]Recommendation:[/]");
            AnsiConsole.MarkupLine("  Run [bold]sim-world migrate[/] to upgrade the world to the latest schemas.");
            AnsiConsole.MarkupLine("  Use [bold]--dry-run[/] to preview changes before applying.");
        }

        if (result.Compatibility == Compatibility.Incompatible)
        {
            AnsiConsole.MarkupLine("\n[red]Error:[/]");
            AnsiConsole.MarkupLine($"  This world requires Sim-World version {metadata.CreatedWithVersion} or newer.");
            AnsiConsole.MarkupLine("  The world cannot be loaded with the current version.");
        }
    }

    private string DetermineSchemaStatus(string eventType, int fromVersion, int toVersion, EventSchemaRegistry registry)
    {
        var maxSeverity = SchemaChangeSeverity.NonBreaking;

        for (int v = fromVersion + 1; v <= toVersion; v++)
        {
            var schema = registry.GetSchema(eventType, v);
            if (schema != null && schema.Severity > maxSeverity)
            {
                maxSeverity = schema.Severity;
            }
        }

        return maxSeverity switch
        {
            SchemaChangeSeverity.NonBreaking => "[green]OK (auto)[/]",
            SchemaChangeSeverity.MigrationRecommended => "[yellow]Migrate[/]",
            SchemaChangeSeverity.MigrationRequired => "[red]Required[/]",
            _ => "[dim]Unknown[/]"
        };
    }
}
