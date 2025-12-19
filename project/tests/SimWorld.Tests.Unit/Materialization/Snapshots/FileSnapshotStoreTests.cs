using System;
using Plate.TimeDete.Time.Primitives;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

public sealed class FileSnapshotStoreTests
{
    private static string CreateTempRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "SimWorld_FileSnapshotStoreTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    [Fact]
    public async Task Save_and_List_and_Load_round_trips_payload()
    {
        var root = CreateTempRoot();
        try
        {
            var tick = CanonicalTick.FromLong(42);
            var worldId = "world_fs_roundtrip";
            var now = DateTimeOffset.UtcNow;

            var store = new FileSnapshotStore(root, clock: () => now, simWorldVersion: "1.0.0-test");

            await using var payload = new MemoryStream(new byte[] { 1, 2, 3, 4, 5 });
            await store.SaveSnapshotAsync(worldId, tick, payload);

            var snapshots = await store.ListSnapshotsAsync(worldId);
            Assert.Single(snapshots);

            var snapshot = snapshots[0];
            Assert.Equal(worldId, snapshot.WorldId);
            Assert.Equal(tick, snapshot.Tick);
            Assert.Equal("1.0.0-test", snapshot.SimWorldVersion);
            Assert.Equal(5, snapshot.CompressedSizeBytes);

            await using var loaded = await store.LoadSnapshotAsync(snapshot.Id);
            var buffer = new byte[5];
            var read = await loaded.ReadAsync(buffer, 0, buffer.Length);
            Assert.Equal(5, read);
            Assert.Equal(new byte[] { 1, 2, 3, 4, 5 }, buffer);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public async Task GetNearestSnapshotAsync_returns_snapshot_at_or_before_target_tick()
    {
        var root = CreateTempRoot();
        try
        {
            var worldId = "world_fs_nearest";
            var store = new FileSnapshotStore(root, clock: () => DateTimeOffset.UtcNow);

            async Task SaveAt(long tickValue)
            {
                var tick = CanonicalTick.FromLong(tickValue);
                await using var payload = new MemoryStream(new byte[] { (byte)tickValue });
                await store.SaveSnapshotAsync(worldId, tick, payload);
            }

            await SaveAt(10);
            await SaveAt(20);
            await SaveAt(30);

            var nearest = await store.GetNearestSnapshotAsync(worldId, CanonicalTick.FromLong(25));
            Assert.NotNull(nearest);
            Assert.Equal(20, nearest!.Tick.Value);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
