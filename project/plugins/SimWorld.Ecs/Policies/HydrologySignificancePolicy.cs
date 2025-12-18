using System;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Abstractions.Events;
using SimWorld.EventSourcing;
using AbstractionsWorldEvent = SimWorld.Abstractions.WorldEvent;
using WorldEvent = SimWorld.Abstractions.WorldEvent;
using EventSourcingWorldStateContext = SimWorld.Abstractions.EventSourcing.IWorldStateContext;

namespace SimWorld.Ecs.Policies;

/// <summary>
/// Significance policy for hydrology events.
/// Filters out minor hydrological changes.
/// </summary>
public class HydrologySignificancePolicy : ISignificancePolicy
{
    private readonly float _minFloodDischarge;

    public HydrologySignificancePolicy(float minFloodDischarge)
    {
        _minFloodDischarge = minFloodDischarge;
    }

    public static HydrologySignificancePolicy Default => new(
        1_000_000.0f // 1 million m^3/s for MegaFlood
    );

    public bool ShouldEmit(AbstractionsWorldEvent candidate, EventSourcingWorldStateContext context)
    {
        if (candidate is null) throw new ArgumentNullException(nameof(candidate));

        return candidate.EventType switch
        {
            Rfc005EventTypes.HydrologyEvents.MegaFlood => EvaluateMegaFlood(candidate),
            _ => true
        };
    }

    private bool EvaluateMegaFlood(AbstractionsWorldEvent candidate)
    {
        try
        {
            using var doc = JsonDocument.Parse(candidate.Payload.RootElement.GetRawText());
            if (doc.RootElement.TryGetProperty("peakDischarge", out var dischargeProp) && dischargeProp.TryGetSingle(out float discharge))
            {
                return discharge >= _minFloodDischarge;
            }
            return true;
        }
        catch (JsonException)
        {
            return true;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
        catch (NotSupportedException)
        {
            return true;
        }
    }
}
