using System.ComponentModel;
using System.Text.Json;
using SimWorld.Console.Command.Infrastructure;
using Spectre.Console;
using Spectre.Console.Cli;

namespace SimWorld.Console.Command.Commands;

public sealed class SchemaValidateCommandSettings : CommandSettings
{
    [CommandOption("-d|--directory <PATH>")]
    [Description("Directory containing schema files (default: ./schemas)")]
    public string SchemasDirectory { get; set; } = "schemas";

    [CommandOption("--strict")]
    [Description("Enable strict validation (fail on warnings)")]
    public bool Strict { get; set; }
}

/// <summary>
/// Validates schema files in a directory.
/// </summary>
public sealed class SchemaValidateCommand : Command<SchemaValidateCommandSettings>
{
    public override int Execute(CommandContext context, SchemaValidateCommandSettings settings)
    {
        using var cliContext = new CliContext();

        if (!Directory.Exists(settings.SchemasDirectory))
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Schema directory not found: {settings.SchemasDirectory}");
            return 1;
        }

        var eventsDir = Path.Combine(settings.SchemasDirectory, "events");
        var entitiesDir = Path.Combine(settings.SchemasDirectory, "entities");

        var errors = new List<ValidationIssue>();
        var warnings = new List<ValidationIssue>();
        var validated = 0;

        // Validate events directory
        if (Directory.Exists(eventsDir))
        {
            validated += ValidateDirectory(eventsDir, "events", errors, warnings);
        }

        // Validate entities directory
        if (Directory.Exists(entitiesDir))
        {
            validated += ValidateDirectory(entitiesDir, "entities", errors, warnings);
        }

        // Display results
        AnsiConsole.MarkupLine($"\n[bold]Validation Results[/]");
        AnsiConsole.MarkupLine($"  Schemas validated: {validated}");
        AnsiConsole.MarkupLine($"  Errors: [red]{errors.Count}[/]");
        AnsiConsole.MarkupLine($"  Warnings: [yellow]{warnings.Count}[/]");

        if (errors.Count > 0)
        {
            AnsiConsole.MarkupLine("\n[red bold]Errors:[/]");
            foreach (var error in errors)
            {
                AnsiConsole.MarkupLine($"  [red]✗[/] {error.File}: {error.Message}");
            }
        }

        if (warnings.Count > 0)
        {
            AnsiConsole.MarkupLine("\n[yellow bold]Warnings:[/]");
            foreach (var warning in warnings)
            {
                AnsiConsole.MarkupLine($"  [yellow]⚠[/] {warning.File}: {warning.Message}");
            }
        }

        if (errors.Count == 0 && (warnings.Count == 0 || !settings.Strict))
        {
            AnsiConsole.MarkupLine("\n[green]✓ All schemas are valid.[/]");
            return 0;
        }

        return errors.Count > 0 || (settings.Strict && warnings.Count > 0) ? 1 : 0;
    }

    private int ValidateDirectory(string directory, string type, List<ValidationIssue> errors, List<ValidationIssue> warnings)
    {
        var schemaFiles = Directory.GetFiles(directory, "*.schema.json");
        var versionedCount = 0;

        foreach (var file in schemaFiles)
        {
            var fileName = Path.GetFileName(file);

            // Check if it's a versioned schema file
            if (!IsVersionedSchemaFile(fileName))
            {
                // Non-versioned files are okay but noted
                continue;
            }

            versionedCount++;
            ValidateSchemaFile(file, fileName, errors, warnings);
        }

        // Check for version continuity
        ValidateVersionContinuity(schemaFiles, type, errors, warnings);

        return versionedCount;
    }

    private bool IsVersionedSchemaFile(string fileName)
    {
        // Pattern: name.v{version}.schema.json
        var parts = fileName.Split('.');
        if (parts.Length < 4) return false;

        var versionPart = parts[^3]; // e.g., "v1", "v2"
        return versionPart.StartsWith("v", StringComparison.Ordinal) &&
               int.TryParse(versionPart.AsSpan(1), out _);
    }

    private void ValidateSchemaFile(string filePath, string fileName, List<ValidationIssue> errors, List<ValidationIssue> warnings)
    {
        try
        {
            var json = File.ReadAllText(filePath);
            var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Check for required JSON Schema properties
            if (!root.TryGetProperty("type", out _))
            {
                warnings.Add(new ValidationIssue(fileName, "Missing 'type' property"));
            }

            if (!root.TryGetProperty("$schema", out _))
            {
                warnings.Add(new ValidationIssue(fileName, "Missing '$schema' property"));
            }

            // Check for $simworld metadata block
            if (root.TryGetProperty("$simworld", out var simworld))
            {
                ValidateSimworldMetadata(simworld, fileName, errors, warnings);
            }
            else
            {
                warnings.Add(new ValidationIssue(fileName, "Missing '$simworld' metadata block"));
            }

            // Check for properties if type is object
            if (root.TryGetProperty("type", out var typeEl) &&
                typeEl.GetString() == "object" &&
                !root.TryGetProperty("properties", out _))
            {
                warnings.Add(new ValidationIssue(fileName, "Object type schema missing 'properties'"));
            }
        }
        catch (JsonException ex)
        {
            errors.Add(new ValidationIssue(fileName, $"Invalid JSON: {ex.Message}"));
        }
        catch (System.IO.IOException ex)
        {
            errors.Add(new ValidationIssue(fileName, $"Failed to read: {ex.Message}"));
        }
        catch (UnauthorizedAccessException ex)
        {
            errors.Add(new ValidationIssue(fileName, $"Failed to read: {ex.Message}"));
        }
    }

    private void ValidateSimworldMetadata(JsonElement simworld, string fileName, List<ValidationIssue> errors, List<ValidationIssue> warnings)
    {
        // Check for version
        if (!simworld.TryGetProperty("version", out _))
        {
            errors.Add(new ValidationIssue(fileName, "$simworld.version is required"));
        }

        // Check for severity
        if (simworld.TryGetProperty("severity", out var severity))
        {
            var severityStr = severity.GetString();
            var validSeverities = new[] { "non-breaking", "migration-recommended", "migration-required" };
            if (severityStr != null && !validSeverities.Contains(severityStr))
            {
                errors.Add(new ValidationIssue(fileName, $"Invalid severity: {severityStr}"));
            }
        }
        else
        {
            warnings.Add(new ValidationIssue(fileName, "$simworld.severity is recommended"));
        }
    }

    private void ValidateVersionContinuity(string[] schemaFiles, string type, List<ValidationIssue> errors, List<ValidationIssue> warnings)
    {
        // Group by base name
        var byBase = schemaFiles
            .Select(f => new { Path = f, Name = Path.GetFileName(f) })
            .Where(f => IsVersionedSchemaFile(f.Name))
            .GroupBy(f => ExtractBaseName(f.Name));

        foreach (var group in byBase)
        {
            var versions = group
                .Select(f => ExtractVersion(f.Name))
                .OrderBy(v => v)
                .ToList();

            // Check for gaps
            for (int i = 1; i < versions.Count; i++)
            {
                if (versions[i] != versions[i - 1] + 1)
                {
                    warnings.Add(new ValidationIssue(
                        $"{type}/{group.Key}",
                        $"Version gap: v{versions[i - 1]} → v{versions[i]}"));
                }
            }

            // Check that v1 exists
            if (versions.Count > 0 && versions[0] != 1)
            {
                warnings.Add(new ValidationIssue(
                    $"{type}/{group.Key}",
                    $"Missing v1 (first version is v{versions[0]})"));
            }
        }
    }

    private string ExtractBaseName(string fileName)
    {
        // speciation.v1.schema.json -> speciation
        var parts = fileName.Split('.');
        return parts.Length >= 4 ? string.Join(".", parts[..^3]) : fileName;
    }

    private int ExtractVersion(string fileName)
    {
        var parts = fileName.Split('.');
        if (parts.Length >= 3)
        {
            var versionPart = parts[^3];
            if (versionPart.StartsWith("v", StringComparison.Ordinal) && int.TryParse(versionPart.AsSpan(1), out var version))
            {
                return version;
            }
        }
        return 0;
    }

    private record ValidationIssue(string File, string Message);
}
