using System;
using System.Collections.Generic;
using System.IO;
using Nuke.Common;
using Nuke.Common.IO;

// Lightweight build configuration component to avoid hard-coded paths in Build.cs
// Reads an optional JSON file at build/nuke/build.config.json. Falls back to sensible defaults.

interface IBuildConfig : INukeBuild
{
    AbsolutePath BuildConfigPath => RootDirectory / "build.config.json";

    BuildConfig Config => BuildConfig.Load(BuildConfigPath);
}

class BuildConfig
{
    public string SourceDir { get; set; } = "project";
    public List<string> PublishProjectPaths { get; set; } = new();

    public static BuildConfig Load(AbsolutePath configPath)
    {
        try
        {
            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                var cfg = System.Text.Json.JsonSerializer.Deserialize<BuildConfig>(json);
                return MergeDefaults(cfg ?? new BuildConfig());
            }
        }
        catch (Exception)
        {
            // Fall back to defaults on any error
        }

        return new BuildConfig();
    }

    private static BuildConfig MergeDefaults(BuildConfig cfg)
    {
        cfg.SourceDir = string.IsNullOrWhiteSpace(cfg.SourceDir) ? "project" : cfg.SourceDir;
        cfg.PublishProjectPaths ??= new();
        return cfg;
    }
}
