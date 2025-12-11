using System.ComponentModel;
using System.Text.Json;
using SimWorld.Console.Command.Infrastructure;
using SimWorld.Events.Versioning;
using Spectre.Console;
using Spectre.Console.Cli;

namespace SimWorld.Console.Command.Commands;

/// <summary>
/// Shows details of a specific schema.
/// </summary>
public sealed class SchemaShowCommand : Command<SchemaShowCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandArgument(0, "<EVENT_TYPE>")]
        [Description("The event type to show (e.g., Speciation, Genesis)")]
        public string EventType { get; set; } = string.Empty;

        [CommandOption("-v|--version <VERSION>")]
        [Description("Specific version to show (default: latest)")]
        public int? Version { get; set; }

        [CommandOption("-d|--directory <PATH>")]
        [Description("Directory containing schema files (default: ./schemas)")]
        public string SchemasDirectory { get; set; } = "schemas";

        [CommandOption("--json")]
        [Description("Output raw JSON schema")]
        public bool OutputJson { get; set; }
    }

    public override int Execute(CommandContext context, Settings settings)
    {
        using var cliContext = new CliContext();

        // Load schemas
        if (!Directory.Exists(settings.SchemasDirectory))
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Schema directory not found: {settings.SchemasDirectory}");
            return 1;
        }

        cliContext.EnsureSchemasLoaded(settings.SchemasDirectory);

        // Determine version
        int version = settings.Version ?? cliContext.Registry.GetLatestVersion(settings.EventType);

        if (version == 0)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] No schema found for event type: {settings.EventType}");
            return 1;
        }

        var schema = cliContext.Registry.GetSchema(settings.EventType, version);

        if (schema == null)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Schema not found for {settings.EventType} v{version}");
            return 1;
        }

        if (settings.OutputJson)
        {
            OutputJsonSchema(settings, schema.EventType, version);
            return 0;
        }

        // Display schema details
        var panel = new Panel(BuildSchemaDetails(schema, cliContext.Registry))
            .Header($"[bold]{schema.EventType}[/] v{schema.Version}")
            .Border(BoxBorder.Rounded);

        AnsiConsole.Write(panel);

        // Show all versions
        var allVersions = cliContext.Registry.GetAllVersions(settings.EventType);
        if (allVersions.Count > 1)
        {
            AnsiConsole.MarkupLine("\n[dim]Available versions:[/]");
            foreach (var v in allVersions)
            {
                var marker = v.Version == version ? "[bold green]→[/] " : "  ";
                AnsiConsole.MarkupLine($"{marker}v{v.Version} ({v.SemanticVersion ?? "N/A"})");
            }
        }

        return 0;
    }

    private static string BuildSchemaDetails(EventSchemaInfo schema, EventSchemaRegistry registry)
    {
        var lines = new List<string>
        {
            $"[bold]Event Type:[/] {schema.EventType}",
            $"[bold]Version:[/] {schema.Version}",
            $"[bold]Semantic Version:[/] {schema.SemanticVersion ?? "Not specified"}",
            $"[bold]Severity:[/] {FormatSeverity(schema.Severity)}",
            $"[bold]Released At:[/] {schema.ReleasedAt:yyyy-MM-dd HH:mm:ss}"
        };

        if (!string.IsNullOrEmpty(schema.DeprecationMessage))
        {
            lines.Add($"[bold]Deprecated:[/] [yellow]{schema.DeprecationMessage}[/]");
        }

        if (schema.SuccessorVersion.HasValue)
        {
            lines.Add($"[bold]Successor Version:[/] v{schema.SuccessorVersion.Value}");
        }

        var latestVersion = registry.GetLatestVersion(schema.EventType);
        if (schema.Version < latestVersion)
        {
            lines.Add($"\n[yellow]Note:[/] A newer version (v{latestVersion}) is available.");
        }

        return string.Join("\n", lines);
    }

    private static string FormatSeverity(SchemaChangeSeverity severity) => severity switch
    {
        SchemaChangeSeverity.NonBreaking => "[green]NonBreaking[/] - No migration needed",
        SchemaChangeSeverity.MigrationRecommended => "[yellow]MigrationRecommended[/] - Migration improves experience",
        SchemaChangeSeverity.MigrationRequired => "[red]MigrationRequired[/] - Migration required for processing",
        _ => severity.ToString()
    };

    private static void OutputJsonSchema(Settings settings, string eventType, int version)
    {
        // Try to read the actual schema file
        var eventsDir = Path.Combine(settings.SchemasDirectory, "events");
        var fileName = $"{ToKebabCase(eventType)}.v{version}.schema.json";
        var filePath = Path.Combine(eventsDir, fileName);

        if (!File.Exists(filePath))
        {
            // Try snake_case
            fileName = $"{ToSnakeCase(eventType)}.v{version}.schema.json";
            filePath = Path.Combine(eventsDir, fileName);
        }

        if (File.Exists(filePath))
        {
            var json = File.ReadAllText(filePath);
            global::System.Console.WriteLine(json);
        }
        else
        {
            AnsiConsole.MarkupLine($"[yellow]Warning:[/] Schema file not found at expected path: {filePath}");
        }
    }

    private static string ToKebabCase(string pascalCase)
    {
        if (string.IsNullOrEmpty(pascalCase)) return pascalCase;

        return string.Concat(
            pascalCase.Select((c, i) =>
                i > 0 && char.IsUpper(c)
                    ? "-" + char.ToLowerInvariant(c)
                    : char.ToLowerInvariant(c).ToString()));
    }

    private static string ToSnakeCase(string pascalCase)
    {
        if (string.IsNullOrEmpty(pascalCase)) return pascalCase;

        return string.Concat(
            pascalCase.Select((c, i) =>
                i > 0 && char.IsUpper(c)
                    ? "_" + char.ToLowerInvariant(c)
                    : char.ToLowerInvariant(c).ToString()));
    }
}
