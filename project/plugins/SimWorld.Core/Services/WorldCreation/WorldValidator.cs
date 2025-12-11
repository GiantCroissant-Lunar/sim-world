using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Space;
using SimWorld.WorldCreation;
using System.Text.Json;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Validates world is ready for simulation.
/// </summary>
public class WorldValidator
{
    private readonly IEventStore _events;
    private readonly IRegionRepository _regions;
    private readonly IHeightfieldService _heightfield;
    private readonly IPrimordialLexemeRepository _lexemes;

    public WorldValidator(
        IEventStore events,
        IRegionRepository regions,
        IHeightfieldService heightfield,
        IPrimordialLexemeRepository lexemes)
    {
        _events = events;
        _regions = regions;
        _heightfield = heightfield;
        _lexemes = lexemes;
    }

    public virtual async Task<WorldValidationResult> ValidateAsync(
        string worldId,
        CancellationToken ct)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        // 1. Verify hash chain integrity
        var chainResult = await _events.VerifyIntegrity(worldId, ct).ConfigureAwait(false);
        if (!chainResult.IsValid)
        {
            var message = string.IsNullOrWhiteSpace(chainResult.Message)
                ? "Hash chain integrity check failed"
                : chainResult.Message!;
            errors.Add(message);
        }

        // 2. Verify Genesis event exists (by querying for at least one Genesis event)
        var genesisQuery = new EventQuery
        {
            WorldId = worldId,
            EventTypes = new[] { Rfc020EventTypes.WorldEvents.Genesis }
        };

        var genesisEvents = await _events.QueryEvents(genesisQuery, ct).ConfigureAwait(false);
        if (genesisEvents.Count == 0)
        {
            errors.Add("Genesis event missing or invalid");
        }

        // 3. Verify regions exist and are connected
        var regions = await _regions.GetByWorldIdAsync(worldId, ct).ConfigureAwait(false);
        if (regions.Count == 0)
            errors.Add("No regions found");

        var connectivity = ValidateRegionConnectivity(regions);
        if (!connectivity.IsConnected)
            errors.Add($"Region graph has {connectivity.ComponentCount} disconnected components");

        // 4. Verify region polygons
        foreach (var region in regions)
        {
            var validation = RegionPolygonValidator.Validate(region.Vertices);
            if (!validation.IsValid)
            {
                errors.AddRange(validation.Errors.Select(e => $"Region {region.Id}: {e}"));
            }
        }

        // 5. Verify heightfield initialized
        var hasHeightfield = await _heightfield.ExistsAsync(worldId, ct);
        if (!hasHeightfield)
            errors.Add("Heightfield not initialized");

        // 6. Verify primordial vocabulary
        var lexemeCount = await _lexemes.CountAsync().ConfigureAwait(false);
        if (lexemeCount < 100)
            warnings.Add($"Primordial vocabulary is small ({lexemeCount} lexemes)");

        if (lexemeCount == 0)
            errors.Add("Primordial vocabulary is empty");

        // Emit WorldReady event if valid
        if (errors.Count == 0)
        {
            var lastEvent = await _events.GetLastEvent(worldId, ct).ConfigureAwait(false);
            var nextTick = lastEvent?.Tick + 1 ?? 1;

            var payload = new
            {
                RegionCount = regions.Count,
                LexemeCount = lexemeCount,
                ValidationPassed = true
            };

            using var payloadJson = JsonSerializer.SerializeToDocument(payload);

            var worldReadyEvent = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = nextTick,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = Rfc020EventTypes.WorldEvents.WorldReady,
                DomainLayer = "World",
                EntityType = "World",
                EntityId = worldId,
                Payload = payloadJson,
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = "World ready for simulation after validation",
                SignificanceScore = 9
            };

            await _events.AppendEvent(worldReadyEvent, ct).ConfigureAwait(false);
        }

        return new WorldValidationResult
        {
            WorldId = worldId,
            IsReady = errors.Count == 0,
            Warnings = warnings,
            Errors = errors
        };
    }

    private (bool IsConnected, int ComponentCount) ValidateRegionConnectivity(List<Region> regions)
    {
        // Simple connectivity check using BFS
        if (regions.Count == 0) return (false, 0);

        var visited = new HashSet<RegionId>();
        var components = 0;

        foreach (var region in regions)
        {
            if (!visited.Contains(region.Id))
            {
                components++;
                var queue = new Queue<RegionId>();
                queue.Enqueue(region.Id);
                visited.Add(region.Id);

                while (queue.Count > 0)
                {
                    var currentId = queue.Dequeue();
                    var currentRegion = regions.First(r => r.Id == currentId);

                    foreach (var neighborId in currentRegion.NeighborIds)
                    {
                        if (!visited.Contains(neighborId))
                        {
                            visited.Add(neighborId);
                            queue.Enqueue(neighborId);
                        }
                    }
                }
            }
        }

        return (components == 1, components);
    }
}
