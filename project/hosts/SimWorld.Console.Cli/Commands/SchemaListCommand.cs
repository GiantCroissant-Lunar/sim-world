using System.ComponentModel;
using SimWorld.Console.Command.Infrastructure;
using SimWorld.Events.Versioning;
using Spectre.Console;
using Spectre.Console.Cli;

namespace SimWorld.Console.Command.Commands;

/// <summary>
/// Lists all registered schema versions.
/// </summary>
public sealed class SchemaListCommand : Command<SchemaListCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("-d|--directory <PATH>")]
        [Description("Directory containing schema files (default: ./schemas)")]
        public string SchemasDirectory { get; set; } = "schemas";

        [CommandOption("-t|--type <TYPE>")]
        [Description("Filter by schema type (events, entities, or all)")]
        public string? SchemaType { get; set; }

        [CommandOption("-e|--event <EVENT>")]
        [Description("Filter by specific event type name")]
        public string? EventType { get; set; }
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

        var allSchemas = cliContext.Registry.GetAllSchemas().ToList();

        if (allSchemas.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No schemas found.[/]");
            return 0;
        }

        // Filter by event type if specified
        if (!string.IsNullOrEmpty(settings.EventType))
        {
            allSchemas = allSchemas
                .Where(s => s.EventType.Contains(settings.EventType, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Group and display
        var grouped = allSchemas
            .GroupBy(s => s.EventType)
            .OrderBy(g => g.Key);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Event Type")
            .AddColumn("Version")
            .AddColumn("Semantic")
            .AddColumn("Severity")
            .AddColumn("Deprecated");

        foreach (var group in grouped)
        {
            var isFirst = true;
            foreach (var schema in group.OrderBy(s => s.Version))
            {
                var eventType = isFirst ? $"[bold]{group.Key}[/]" : "";
                var severity = schema.Severity switch
                {
                    SchemaChangeSeverity.NonBreaking => "[green]NonBreaking[/]",
                    SchemaChangeSeverity.MigrationRecommended => "[yellow]MigrationRecommended[/]",
                    SchemaChangeSeverity.MigrationRequired => "[red]MigrationRequired[/]",
                    _ => schema.Severity.ToString()
                };
                var deprecated = string.IsNullOrEmpty(schema.DeprecationMessage)
                    ? ""
                    : $"[dim]{schema.DeprecationMessage}[/]";

                table.AddRow(
                    eventType,
                    $"v{schema.Version}",
                    schema.SemanticVersion ?? "-",
                    severity,
                    deprecated);

                isFirst = false;
            }
        }

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine($"\n[dim]Total: {allSchemas.Count} schema(s) for {grouped.Count()} event type(s)[/]");

        return 0;
    }
}
