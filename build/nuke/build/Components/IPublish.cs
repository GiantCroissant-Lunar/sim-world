using System;
using System.IO;
using System.Linq;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.ProjectModel;
using Nuke.Common.Tools.DotNet;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

interface IPublish : ICompile
{
    // Base artifacts root: build/_artifacts
    AbsolutePath ArtifactsRoot => RootDirectory / ".." / "_artifacts";

    // Versioned subfolder using GitVersion from the Build class when available
    string ArtifactsVersion => this is Build b ? b.GitVersionNuGet : "0.0.0-local";

    // Final publish directory: build/_artifacts/{version}
    AbsolutePath PublishDirectory => ArtifactsRoot / ArtifactsVersion;

    // Per-version build logs directory: build/_artifacts/{version}/build-logs
    AbsolutePath BuildLogsDirectory => PublishDirectory / "build-logs";

    [Parameter("Runtime identifier for publishing")]
    string Runtime => TryGetValue(() => Runtime) ?? "win-x64";

    bool SelfContained => true;

    Target Publish => _ => _
        .DependsOn<IRestore>()
        .AssuredAfterFailure()
        .Executes(() =>
        {
            // Ensure build-logs directory exists for this version before writing logs
            Directory.CreateDirectory(BuildLogsDirectory);

            var buildConfig = this as IBuildConfig;
            var configuredProjects = buildConfig?.Config?.PublishProjectPaths;

            if (configuredProjects != null && configuredProjects.Count > 0)
            {
                foreach (var relativePath in configuredProjects)
                {
                    var projectPath = RootDirectory / relativePath;
                    var projectName = Path.GetFileNameWithoutExtension(projectPath);

                    var timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ssZ");
                    var metaFile = Path.Combine((string)BuildLogsDirectory, $"publish-{timestamp}.log");
                    File.AppendAllText(metaFile,
                        $"Publish run at {DateTime.UtcNow:o}{Environment.NewLine}" +
                        $"Version: {ArtifactsVersion}{Environment.NewLine}" +
                        $"Runtime: {Runtime}{Environment.NewLine}" +
                        $"Configuration: {Configuration}{Environment.NewLine}" +
                        $"Project: {projectName}{Environment.NewLine}");

                    try
                    {
                        DotNetPublish(s => s
                            .SetProject(projectPath)
                            .SetConfiguration(Configuration)
                            .SetOutput(PublishDirectory / projectName)
                            .SetRuntime(Runtime)
                            .SetSelfContained(SelfContained));

                        File.AppendAllText(metaFile,
                            $"Status: Success{Environment.NewLine}{Environment.NewLine}");
                    }
                    catch (Exception ex)
                    {
                        File.AppendAllText(metaFile,
                            $"Status: Failed{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
                        throw;
                    }
                }
            }
            else
            {
                var projects = Solution.AllProjects
                    .Where(p => p.GetProperty<string>("OutputType") == "Exe" ||
                                p.GetProperty<string>("OutputType") == "WinExe")
                    .ToList();

                foreach (var project in projects)
                {
                    var timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ssZ");
                    var metaFile = Path.Combine((string)BuildLogsDirectory, $"publish-{timestamp}.log");
                    File.AppendAllText(metaFile,
                        $"Publish run at {DateTime.UtcNow:o}{Environment.NewLine}" +
                        $"Version: {ArtifactsVersion}{Environment.NewLine}" +
                        $"Runtime: {Runtime}{Environment.NewLine}" +
                        $"Configuration: {Configuration}{Environment.NewLine}" +
                        $"Project: {project.Name}{Environment.NewLine}");

                    try
                    {
                        DotNetPublish(s => s
                            .SetProject(project)
                            .SetConfiguration(Configuration)
                            .SetOutput(PublishDirectory / project.Name)
                            .SetRuntime(Runtime)
                            .SetSelfContained(SelfContained));

                        File.AppendAllText(metaFile,
                            $"Status: Success{Environment.NewLine}{Environment.NewLine}");
                    }
                    catch (Exception ex)
                    {
                        File.AppendAllText(metaFile,
                            $"Status: Failed{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
                        throw;
                    }
                }
            }
        });

    Target PublishLatest => _ => _
        .DependsOn(Publish)
        .Executes(() =>
        {
            // Maintain a stable "latest" alias for tools like Aspire that expect
            // a fixed artifacts root while still keeping versioned directories.
            var latestDir = ArtifactsRoot / "latest";

            if (Directory.Exists(latestDir))
            {
                Directory.Delete(latestDir, recursive: true);
            }

            PublishDirectory.Copy(
                target: latestDir,
                ExistsPolicy.MergeAndOverwrite);
        });
}
