using SimWorld.Console.Command.Commands;
using SimWorld.Console.Command.Infrastructure;
using Spectre.Console.Cli;

namespace SimWorld.Console.Command;

/// <summary>
/// Entry point for configuring and running the SimWorld CLI command app.
/// </summary>
public static class SimWorldCli
{
    /// <summary>
    /// Creates a configured Spectre.Console.Cli <see cref="CommandApp"/> for SimWorld.
    /// </summary>
    public static CommandApp CreateApp()
    {
        var app = new CommandApp();

        app.Configure(config =>
        {
            config.SetApplicationName("sim-world");
            config.SetApplicationVersion("1.0.0");

            // Schema commands
            config.AddBranch("schema", schema =>
            {
                schema.SetDescription("Schema management commands");

                schema.AddCommand<SchemaListCommand>("list")
                    .WithDescription("List all registered schema versions");

                schema.AddCommand<SchemaShowCommand>("show")
                    .WithDescription("Show details of a specific schema");

                schema.AddCommand<SchemaValidateCommand>("validate")
                    .WithDescription("Validate schema files in a directory");
            });

            // Migration commands
            config.AddCommand<MigrateCommand>("migrate")
                .WithDescription("Migrate a world to the latest schema versions");

            config.AddCommand<CheckCompatibilityCommand>("check-compatibility")
                .WithDescription("Check world compatibility with current application version");
        });

        return app;
    }

    /// <summary>
    /// Runs the SimWorld CLI with the specified arguments.
    /// </summary>
    public static int Run(string[] args)
    {
        var app = CreateApp();
        return app.Run(args);
    }
}
