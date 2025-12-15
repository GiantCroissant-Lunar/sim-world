using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.EventSourcing;
using SimWorld.Storage;
using SimWorld.Window.Avalonia.Services.InMemory;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public sealed class SimWorldSessionPatchApplierTests
{
    [Fact]
    public async Task ApplyAsync_valid_patch_appends_events_and_heads_match()
    {
        var store = new InMemoryEventStore();
        var worldId = $"world_patch_{Guid.NewGuid():N}";

        using var empty = JsonDocument.Parse("{}");

        var world0 = await store.AppendAsync(worldId, "Genesis", "World", "World", worldId, empty, 0);
        var language0 = await store.AppendAsync(worldId, "DomainInitialized", "Language", "World", worldId, empty, 0);

        var anchorTick = 0L;
        var anchorHeads = await store.GetDomainHeadsAsync(worldId, anchorTick);

        var patchEventTick = 5L;
        var patchEventType = "TestEvent";
        var patchEntityType = "World";
        var patchEntityId = worldId;

        var anchorLanguage = anchorHeads.Single(h => h.DomainLayer == "Language");

        using var patchPayloadDoc = JsonDocument.Parse("{\"x\": 1}");
        var expectedHash = global::Plate.TimeDete.Traceability.HashChain.CanonicalJsonHashComputer.ComputeHash(
            schemaVersion: 1,
            tick: patchEventTick,
            eventType: patchEventType,
            domainLayer: "Language",
            entityType: patchEntityType,
            entityId: patchEntityId,
            payload: patchPayloadDoc,
            previousHash: anchorLanguage.HeadHash);

        var patch = new SimWorldSessionPatch
        {
            SchemaVersion = 1,
            PatchId = Guid.NewGuid(),
            SessionId = Guid.NewGuid(),
            WorldId = worldId,
            Anchor = new SimWorldAnchor
            {
                WorldId = worldId,
                CanonicalTick = anchorTick,
                DomainHeads = anchorHeads
            },
            EndDomainHeads = new List<DomainHead>
            {
                new()
                {
                    DomainLayer = "World",
                    HeadHash = world0.Hash,
                    HeadTick = world0.Tick
                },
                new()
                {
                    DomainLayer = "Language",
                    HeadHash = expectedHash,
                    HeadTick = patchEventTick
                }
            },
            DomainPatches = new List<SimWorldDomainPatch>
            {
                new()
                {
                    DomainLayer = "Language",
                    Events = new List<SimWorldPatchEvent>
                    {
                        new()
                        {
                            SchemaVersion = 1,
                            Tick = patchEventTick,
                            EventType = patchEventType,
                            DomainLayer = "Language",
                            EntityType = patchEntityType,
                            EntityId = patchEntityId,
                            Payload = patchPayloadDoc.RootElement.Clone(),
                            PreviousHash = anchorLanguage.HeadHash,
                            Hash = expectedHash
                        }
                    }
                }
            },
            ExportedAt = DateTimeOffset.UtcNow
        };

        var applier = new SimWorldSessionPatchApplier(store);
        var result = await applier.ApplyAsync(patch);

        Assert.True(result.IsApplied, result.Message);

        var heads = await store.GetChainHeadsAsync(worldId);
        Assert.Equal(expectedHash, heads["Language"]);
        Assert.Equal(world0.Hash, heads["World"]);

        Assert.True(await store.VerifyChainAsync(worldId));
    }

    [Fact]
    public async Task ApplyAsync_fails_when_anchor_heads_do_not_match()
    {
        var store = new InMemoryEventStore();
        var worldId = $"world_patch_{Guid.NewGuid():N}";

        using var empty = JsonDocument.Parse("{}");

        _ = await store.AppendAsync(worldId, "Genesis", "World", "World", worldId, empty, 0);
        _ = await store.AppendAsync(worldId, "DomainInitialized", "Language", "World", worldId, empty, 0);

        var anchorTick = 0L;
        var anchorHeads = await store.GetDomainHeadsAsync(worldId, anchorTick);

        var tampered = anchorHeads
            .Select(h => h.DomainLayer == "Language"
                ? h with { HeadHash = new string('a', h.HeadHash.Length) }
                : h)
            .ToArray();

        var patch = new SimWorldSessionPatch
        {
            SchemaVersion = 1,
            PatchId = Guid.NewGuid(),
            WorldId = worldId,
            Anchor = new SimWorldAnchor
            {
                WorldId = worldId,
                CanonicalTick = anchorTick,
                DomainHeads = tampered
            },
            EndDomainHeads = anchorHeads,
            DomainPatches = Array.Empty<SimWorldDomainPatch>()
        };

        var applier = new SimWorldSessionPatchApplier(store);
        var result = await applier.ApplyAsync(patch);

        Assert.False(result.IsApplied);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }
}
