using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Api;
using SimWorld.EventSourcing;
using SimWorld.Storage;
using WatsonWebserver.Core;
using Xunit;

namespace SimWorld.Tests.Integration.Api;

[Trait("Category", "Integration")]
public sealed class SessionPatchApplyApiTests
{
    [Fact]
    public async Task ApplyPatchEndpoint_AppliesPatch_WhenAnchorAndHashesMatch()
    {
        var port = GetFreeTcpPort();

        var configuration = new ConfigurationManager
        {
            ["SimWorld:EventStoreProvider"] = "InMemory"
        };

        var services = new ServiceCollection();
        Program.ConfigureServices(services, configuration);

        using var serviceProvider = services.BuildServiceProvider();

        using var server = Program.CreateServer(new WebserverSettings("127.0.0.1", port), serviceProvider);
        server.Start();

        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}/")
        };

        await WaitForHealthyAsync(httpClient);

        var worldId = $"world_patch_{Guid.NewGuid():N}";

        var store = serviceProvider.GetRequiredService<IEventStore>();

        using var genesisPayload = JsonDocument.Parse("{}");
        _ = await store.CreateGenesisAsync(worldId, seed: 0, genesisPayload);

        var anchorHeads = await store.GetDomainHeadsAsync(worldId, canonicalTick: 0);
        var worldAnchor = anchorHeads.Single(h => h.DomainLayer == "World");

        using var patchPayloadDoc = JsonDocument.Parse("{}");
        var patchPayload = patchPayloadDoc.RootElement.Clone();

        using var patchPayloadHashDoc = JsonDocument.Parse(patchPayload.GetRawText());
        var computedHash = global::Plate.TimeDete.Traceability.HashChain.CanonicalJsonHashComputer.ComputeHash(
            schemaVersion: 1,
            tick: 1,
            eventType: "WorldTick1",
            domainLayer: "World",
            entityType: "World",
            entityId: worldId,
            payload: patchPayloadHashDoc,
            previousHash: worldAnchor.HeadHash);

        var patch = new SimWorldSessionPatch
        {
            SchemaVersion = 1,
            PatchId = Guid.NewGuid(),
            SessionId = Guid.NewGuid(),
            WorldId = worldId,
            Anchor = new SimWorldAnchor
            {
                WorldId = worldId,
                CanonicalTick = 0,
                DomainHeads = anchorHeads
            },
            DomainPatches = new[]
            {
                new SimWorldDomainPatch
                {
                    DomainLayer = "World",
                    Events = new[]
                    {
                        new SimWorldPatchEvent
                        {
                            SchemaVersion = 1,
                            Tick = 1,
                            EventType = "WorldTick1",
                            DomainLayer = "World",
                            EntityType = "World",
                            EntityId = worldId,
                            Payload = patchPayload,
                            PreviousHash = worldAnchor.HeadHash,
                            Hash = computedHash,
                            Description = "Integration test patch",
                            SignificanceScore = 1
                        }
                    }
                }
            },
            EndDomainHeads = new[]
            {
                new DomainHead
                {
                    DomainLayer = "World",
                    HeadHash = computedHash,
                    HeadTick = 1
                }
            },
            ExportedAt = DateTimeOffset.UtcNow
        };

        var patchJson = JsonSerializer.Serialize(patch, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        using var content = new StringContent(patchJson, Encoding.UTF8, "application/json");
        using var response = await httpClient.PostAsync($"worlds/{worldId}/patches/apply", content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var responseBody = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<SimWorldSessionPatchApplyResult>(responseBody, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(result);
        Assert.True(result!.IsApplied);
    }

    private static int GetFreeTcpPort()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static async Task WaitForHealthyAsync(HttpClient httpClient)
    {
        for (var i = 0; i < 50; i++)
        {
            try
            {
                using var resp = await httpClient.GetAsync("health");
                if (resp.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch
            {
                // ignore while server starts
            }

            await Task.Delay(20);
        }

        throw new TimeoutException("SimWorld.Api did not become healthy in time.");
    }
}
