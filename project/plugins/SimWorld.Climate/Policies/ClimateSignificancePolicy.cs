using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Abstractions.Events;
using SimWorld.EventSourcing;
using AbstractionsWorldEvent = SimWorld.Abstractions.WorldEvent;
using WorldEvent = SimWorld.Abstractions.WorldEvent;
using EventSourcingWorldStateContext = SimWorld.Abstractions.EventSourcing.IWorldStateContext;

namespace SimWorld.Climate.Policies;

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
        2.0f,
        100.0f);

    public bool ShouldEmit(AbstractionsWorldEvent candidate, EventSourcingWorldStateContext context)
    {
        if (candidate is null) throw new ArgumentNullException(nameof(candidate));

        return candidate.EventType switch
        {
            Rfc005EventTypes.ClimateEvents.Desertification => EvaluateDesertification(candidate),
            _ => true
        };
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Significance evaluation must be resilient to malformed payloads; default behavior is to emit.")]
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
