using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Culture.Abstractions;
using CultureModel = SimWorld.Culture.Abstractions.Culture;
using SimWorld.Time;

namespace SimWorld.Ecs.Systems.Culture;

/// <summary>
/// System for handling cultural value shifts.
/// Manages ValueShift events that change cultural values on sliding scales.
/// </summary>
public sealed class CultureValueSystem : BaseSystem
{
    private readonly ICultureRepository _cultureRepository;
    private readonly string _worldId;

    public CultureValueSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ICultureRepository cultureRepository,
        string worldId)
        : base(world, eventStore, clock)
    {
        _cultureRepository = cultureRepository ?? throw new ArgumentNullException(nameof(cultureRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Shifts a cultural value on its sliding scale.
    /// </summary>
    /// <param name="cultureId">The culture experiencing value shift.</param>
    /// <param name="value">The cultural value being shifted (e.g., "Authority", "Tradition").</param>
    /// <param name="oldValue">Previous value (0.0 to 1.0).</param>
    /// <param name="newValue">New value (0.0 to 1.0).</param>
    /// <param name="cause">Reason for the shift.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated culture.</returns>
    public async Task<CultureModel> ShiftValueAsync(
        string cultureId,
        string value,
        double oldValue,
        double newValue,
        string cause,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cultureId)) throw new ArgumentException("Culture ID required.", nameof(cultureId));
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value name required.", nameof(value));
        if (string.IsNullOrWhiteSpace(cause)) throw new ArgumentException("Cause required.", nameof(cause));
        if (oldValue < 0 || oldValue > 1) throw new ArgumentOutOfRangeException(nameof(oldValue), "Old value must be between 0 and 1.");
        if (newValue < 0 || newValue > 1) throw new ArgumentOutOfRangeException(nameof(newValue), "New value must be between 0 and 1.");

        var culture = await _cultureRepository.GetAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        // Update the value in the culture's values dictionary
        var updatedValues = new Dictionary<string, double>(culture.Values);
        updatedValues[value] = newValue;

        var updatedCulture = culture with { Values = updatedValues };
        await _cultureRepository.UpdateAsync(updatedCulture, cancellationToken)
            .ConfigureAwait(false);

        await EmitValueShiftEventAsync(
            cultureId,
            value,
            oldValue,
            newValue,
            cause,
            cancellationToken).ConfigureAwait(false);

        return updatedCulture;
    }

    /// <summary>
    /// Gets the current value of a cultural attribute.
    /// </summary>
    /// <param name="cultureId">The culture to query.</param>
    /// <param name="value">The value name to retrieve.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The current value, or null if not set.</returns>
    public async Task<double?> GetValueAsync(
        string cultureId,
        string value,
        CancellationToken cancellationToken = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        return culture?.Values.TryGetValue(value, out var currentValue) == true ? currentValue : null;
    }

    /// <summary>
    /// Initializes a set of common cultural values for a new culture.
    /// </summary>
    /// <param name="cultureId">The culture to initialize.</param>
    /// <param name="initialValues">Dictionary of initial values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated culture.</returns>
    public async Task<CultureModel> InitializeValuesAsync(
        string cultureId,
        IDictionary<string, double> initialValues,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cultureId)) throw new ArgumentException("Culture ID required.", nameof(cultureId));
        if (initialValues == null) throw new ArgumentNullException(nameof(initialValues));

        var culture = await _cultureRepository.GetAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        // Validate all values are within bounds
        foreach (var kvp in initialValues)
        {
            if (kvp.Value < 0 || kvp.Value > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(initialValues),
                    $"Value '{kvp.Key}' must be between 0 and 1, but was {kvp.Value}.");
            }
        }

        var updatedCulture = culture with { Values = new Dictionary<string, double>(initialValues) };
        await _cultureRepository.UpdateAsync(updatedCulture, cancellationToken)
            .ConfigureAwait(false);

        return updatedCulture;
    }

    private async Task EmitValueShiftEventAsync(
        string cultureId,
        string value,
        double oldValue,
        double newValue,
        string cause,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            value = value,
            oldValue = oldValue,
            newValue = newValue,
            cause = cause
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "ValueShift",
            DomainLayer = "Culture",
            EntityType = "Culture",
            EntityId = cultureId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Culture '{cultureId}' value '{value}' shifted from {oldValue:F2} to {newValue:F2} due to {cause}.",
            SignificanceScore = CalculateValueShiftSignificance(oldValue, newValue, value)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateValueShiftSignificance(double oldValue, double newValue, string valueName)
    {
        var valueDelta = Math.Abs(newValue - oldValue);

        // Some values are more fundamental to culture than others
        var isFundamentalValue = valueName switch
        {
            "Authority" or "Tradition" or "Religion" => true,
            "Individualism" or "Collectivism" => true,
            "Militarism" or "Pacifism" => true,
            _ => false
        };

        // Base significance on magnitude of change and value importance
        var baseSignificance = valueDelta switch
        {
            > 0.5 => isFundamentalValue ? 9 : 7,
            > 0.3 => isFundamentalValue ? 7 : 5,
            > 0.1 => isFundamentalValue ? 5 : 3,
            > 0.05 => isFundamentalValue ? 3 : 2,
            _ => 1
        };

        return Math.Min(10, Math.Max(1, baseSignificance));
    }
}
