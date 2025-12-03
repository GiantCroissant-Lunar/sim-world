using SimWorld.Cli.Commands;
using SimWorld.Cli.Infrastructure;
using Spectre.Console.Cli;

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

return app.Run(args);
