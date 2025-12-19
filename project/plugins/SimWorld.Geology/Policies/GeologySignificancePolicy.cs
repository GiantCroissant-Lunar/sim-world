using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Abstractions.Events;
using SimWorld.Spatial.Abstractions;
using SimWorld.EventSourcing;
using AbstractionsWorldEvent = SimWorld.Abstractions.WorldEvent;
using WorldEvent = SimWorld.Abstractions.WorldEvent;
using EventSourcingWorldStateContext = SimWorld.Abstractions.EventSourcing.IWorldStateContext;

namespace SimWorld.Geology.Policies;

/// <summary>
/// Significance policy for geological events.
/// Filters out minor geological activities like negligible uplift or micro-tremors.
/// </summary>
public class GeologySignificancePolicy : ISignificancePolicy
{
    private readonly CanonicalLength _minUpliftThreshold;
    private readonly int _minEruptionMagnitude;

    /// <summary>
    /// Initializes a new instance of the <see cref="GeologySignificancePolicy"/> class.
    /// </summary>
    /// <param name="minUpliftThreshold">Minimum uplift height required to emit a PlateUplift event.</param>
    /// <param name="minEruptionMagnitude">Minimum VEI magnitude required to emit a VolcanicEruption event.</param>
    public GeologySignificancePolicy(CanonicalLength minUpliftThreshold, int minEruptionMagnitude)
    {
        _minUpliftThreshold = minUpliftThreshold;
        _minEruptionMagnitude = minEruptionMagnitude;
    }

    /// <summary>
    /// Default configuration: uplift threshold of 0.5 canonical units, VEI 5 eruption.
    /// </summary>
    public static GeologySignificancePolicy Default => new(
        new CanonicalLength(0.5),
        5
    );

    /// <inheritdoc />
    public bool ShouldEmit(AbstractionsWorldEvent candidate, EventSourcingWorldStateContext context)
    {
        if (candidate is null) throw new ArgumentNullException(nameof(candidate));

        return candidate.EventType switch
        {
            Rfc005EventTypes.GeologyEvents.PlateUplift => EvaluatePlateUplift(candidate),
            Rfc005EventTypes.GeologyEvents.VolcanicEruption => EvaluateVolcanicEruption(candidate),
            _ => true // Pass through other events by default
        };
    }

    private bool EvaluatePlateUplift(AbstractionsWorldEvent candidate)
    {
        try
        {
            var root = candidate.Payload.RootElement;
            if (root.TryGetProperty("upliftAmount", out var upliftProp) &&
                upliftProp.TryGetDouble(out double value))
            {
                return value >= _minUpliftThreshold.Value;
            }

            // If we cannot read upliftAmount, default to emitting to avoid dropping significant events.
            return true;
        }
        catch
        {
            return true;
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Significance evaluation must be resilient to malformed payloads; default behavior is to emit.")]
    private bool EvaluateVolcanicEruption(AbstractionsWorldEvent candidate)
    {
        try
        {
            using var doc = JsonDocument.Parse(candidate.Payload.RootElement.GetRawText());
            if (doc.RootElement.TryGetProperty("magnitude", out var magProp) && magProp.TryGetInt32(out int magnitude))
            {
                return magnitude >= _minEruptionMagnitude;
            }
            return true;
        }
        catch
        {
            return true;
        }
    }
}
