using System;
using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Abstractions;

namespace SimWorld.Tests.Oracle.EventSourcing.Fixtures;

/// <summary>
/// Shared helpers for deterministic event generation used by oracle replay tests.
/// </summary>
public sealed class EventReplayFixture
{
    /// <summary>
    /// Generates a deterministic sequence of base world events for the specified
    /// world, using the given seed and length. These events are suitable inputs
    /// to the production <see cref="SimWorld.EventSourcing.EventStore"/>.
    /// </summary>
    public IReadOnlyList<WorldEvent> GenerateDeterministicEvents(
        string worldId,
        int seed,
        int eventCount)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (eventCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(eventCount));
        }

        var rng = new Random(seed);
        var events = new List<WorldEvent>(eventCount);

        for (var i = 0; i < eventCount; i++)
        {
            var tick = i * 10L;
            var recordedAt = DateTimeOffset.UnixEpoch.AddSeconds(tick);

            string eventType;
            string payloadJson;

            if (i == 0)
            {
                eventType = "Genesis";
                payloadJson = $"{{\"Seed\":{seed}}}";
            }
            else if (i % 3 == 0)
            {
                eventType = "EpochStart";
                var epochIndex = 1 + (i / 3);
                payloadJson = $"{{\"Name\":\"Epoch_{epochIndex}\"}}";
            }
            else
            {
                eventType = "PhaseTransition";
                var phaseIndex = rng.Next(1, 1000);
                payloadJson = $"{{\"NewPhase\":\"Phase_{phaseIndex}\"}}";
            }

            var payload = JsonDocument.Parse(payloadJson);

            var baseEvent = new WorldEvent
            {
                Id = $"evt_{i:D4}",
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = tick,
                RecordedAt = recordedAt,
                EventType = eventType,
                DomainLayer = "World",
                EntityType = "World",
                EntityId = worldId,
                Payload = payload,
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = null,
                SignificanceScore = null
            };

            events.Add(baseEvent);
        }

        return events;
    }
}
