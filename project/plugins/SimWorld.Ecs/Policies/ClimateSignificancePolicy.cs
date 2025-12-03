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
/// Significance policy for climate events.
/// Filters out minor climate fluctuations.
/// </summary>
public class ClimateSignificancePolicy : ISignificancePolicy
{
    private readonly float _minTempChange;
    private readonly float _minRainfallChange;

    public ClimateSignificancePolicy(float minTempChange, float minRainfallChange)
    {
        _minTempChange = minTempChange;
        _minRainfallChange = minRainfallChange;
    }

    public static ClimateSignificancePolicy Default => new(
        2.0f,   // 2.0 degrees C
        100.0f  // 100mm rainfall
    );

    public bool ShouldEmit(AbstractionsWorldEvent candidate, EventSourcingWorldStateContext context)
    {
        if (candidate is null) throw new ArgumentNullException(nameof(candidate));

        // For now, we don't have a specific event for generic "ClimateChange" with these fields.
        // The RFC mentions IceAgeStart, Desertification.
        // Desertification has "rainfallChange".
        // Let's filter Desertification based on rainfall change if present.

        return candidate.EventType switch
        {
            Rfc005EventTypes.Climate.Desertification => EvaluateDesertification(candidate),
            _ => true
        };
    }

    private bool EvaluateDesertification(AbstractionsWorldEvent candidate)
    {
        try
        {
            using var doc = JsonDocument.Parse(candidate.Payload.RootElement.GetRawText());
            if (doc.RootElement.TryGetProperty("rainfallChange", out var rainProp) && rainProp.TryGetSingle(out float change))
            {
                return Math.Abs(change) >= _minRainfallChange;
            }
            return true;
        }
        catch
        {
            return true;
        }
    }
}
