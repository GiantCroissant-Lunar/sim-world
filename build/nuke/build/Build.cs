using Nuke.Common;
using UnifyBuild.Nuke;

class Build : UnifyBuildBase
{
    public static int Main() => Execute<Build>(x => x.PublishAllAndSyncLatest);

    protected override BuildContext Context =>
        BuildContextLoader.FromJson(RootDirectory, "build/build.config.json");

    Target PublishAll => _ => _
        .DependsOn(PublishHosts, PublishPlugins);

    Target PublishAllAndSyncLatest => _ => _
        .DependsOn(PublishAll, SyncLatestArtifacts);
}
