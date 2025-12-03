using System;
using System.Collections.Generic;
using SimWorld.Abstractions;

namespace SimWorld.Core.Services;

/// <summary>
/// Default implementation of <see cref="IEventSignificancePolicy"/> that filters
/// events based on configured intervals and significance thresholds.
/// </summary>
public sealed class DefaultEventSignificancePolicy : IEventSignificancePolicy
{
    private readonly Dictionary<(string EventType, string DomainLayer), long> _minimumIntervals;
    private readonly Dictionary<string, int> _minimumSignificanceScores;
    private readonly HashSet<string> _alwaysEmitEventTypes;
    private readonly int _defaultMinimumSignificance;
    private readonly long _defaultMinimumInterval;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultEventSignificancePolicy"/> class
    /// with default settings.
    /// </summary>
    public DefaultEventSignificancePolicy()
        : this(
            minimumIntervals: null,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 1)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultEventSignificancePolicy"/> class
    /// with custom settings.
    /// </summary>
    /// <param name="minimumIntervals">Custom minimum intervals per event type and domain layer.</param>
    /// <param name="minimumSignificanceScores">Custom minimum significance scores per event type.</param>
    /// <param name="alwaysEmitEventTypes">Event types that should always be emitted regardless of interval.</param>
    /// <param name="defaultMinimumSignificance">Default minimum significance score (1-10).</param>
    /// <param name="defaultMinimumInterval">Default minimum interval between events of the same type.</param>
    public DefaultEventSignificancePolicy(
        IReadOnlyDictionary<(string EventType, string DomainLayer), long>? minimumIntervals,
        IReadOnlyDictionary<string, int>? minimumSignificanceScores,
        IEnumerable<string>? alwaysEmitEventTypes,
        int defaultMinimumSignificance = 1,
        long defaultMinimumInterval = 1)
    {
        _minimumIntervals = minimumIntervals is not null
            ? new Dictionary<(string EventType, string DomainLayer), long>(minimumIntervals)
            : new Dictionary<(string EventType, string DomainLayer), long>();

        _minimumSignificanceScores = minimumSignificanceScores is not null
            ? new Dictionary<string, int>(minimumSignificanceScores, StringComparer.Ordinal)
            : new Dictionary<string, int>(StringComparer.Ordinal);

        _alwaysEmitEventTypes = alwaysEmitEventTypes is not null
            ? new HashSet<string>(alwaysEmitEventTypes, StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal)
            {
                // Default always-emit event types
                "Genesis",
                "EpochStart",
                "EpochEnd",
                "Cataclysm",
                "DivineIntervention",
                "Extinction",
                "LanguageSplit",
                "CultureSplit",
                "StateFormed",
                "StateCollapsed"
            };

        _defaultMinimumSignificance = Math.Clamp(defaultMinimumSignificance, 1, 10);
        _defaultMinimumInterval = Math.Max(1, defaultMinimumInterval);

        // Set up default intervals for common high-frequency event types
        SetupDefaultIntervals();
    }

    /// <inheritdoc />
    public bool ShouldEmit(WorldEvent candidate, IWorldStateContext stateContext)
    {
        if (candidate is null) throw new ArgumentNullException(nameof(candidate));
        if (stateContext is null) throw new ArgumentNullException(nameof(stateContext));

        // Always emit certain event types (bypass all checks)
        if (_alwaysEmitEventTypes.Contains(candidate.EventType))
        {
            return true;
        }

        // Check significance score
        var minimumScore = _minimumSignificanceScores.TryGetValue(candidate.EventType, out var score)
            ? score
            : _defaultMinimumSignificance;

        if (candidate.SignificanceScore.HasValue && candidate.SignificanceScore.Value < minimumScore)
        {
            return false;
        }

        // Check minimum interval using state context
        var minimumInterval = GetMinimumInterval(candidate.EventType, candidate.DomainLayer);

        // First try entity-specific last event tick
        var lastEventTick = stateContext.GetLastEventTickForEntity(
            candidate.EventType,
            candidate.DomainLayer,
            candidate.EntityId);

        // Fall back to domain-level last event tick if no entity-specific event found
        lastEventTick ??= stateContext.GetLastEventTick(candidate.EventType, candidate.DomainLayer);

        if (lastEventTick.HasValue)
        {
            var elapsed = candidate.Tick - lastEventTick.Value;
            if (elapsed < minimumInterval)
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public long GetMinimumInterval(string eventType, string domainLayer)
    {
        if (string.IsNullOrEmpty(eventType))
        {
            throw new ArgumentException("Event type cannot be null or empty.", nameof(eventType));
        }

        if (string.IsNullOrEmpty(domainLayer))
        {
            throw new ArgumentException("Domain layer cannot be null or empty.", nameof(domainLayer));
        }

        var key = (eventType, domainLayer);
        return _minimumIntervals.TryGetValue(key, out var interval) ? interval : _defaultMinimumInterval;
    }

    /// <summary>
    /// Sets a custom minimum interval for a specific event type and domain layer combination.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <param name="domainLayer">The domain layer.</param>
    /// <param name="minimumInterval">The minimum interval in ticks.</param>
    public void SetMinimumInterval(string eventType, string domainLayer, long minimumInterval)
    {
        if (string.IsNullOrEmpty(eventType)) throw new ArgumentException("Event type required.", nameof(eventType));
        if (string.IsNullOrEmpty(domainLayer)) throw new ArgumentException("Domain layer required.", nameof(domainLayer));
        if (minimumInterval < 1) throw new ArgumentOutOfRangeException(nameof(minimumInterval), "Must be at least 1.");

        _minimumIntervals[(eventType, domainLayer)] = minimumInterval;
    }

    /// <summary>
    /// Sets a custom minimum significance score for a specific event type.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <param name="minimumScore">The minimum significance score (1-10).</param>
    public void SetMinimumSignificanceScore(string eventType, int minimumScore)
    {
        if (string.IsNullOrEmpty(eventType)) throw new ArgumentException("Event type required.", nameof(eventType));
        if (minimumScore < 1 || minimumScore > 10) throw new ArgumentOutOfRangeException(nameof(minimumScore), "Must be 1-10.");

        _minimumSignificanceScores[eventType] = minimumScore;
    }

    /// <summary>
    /// Adds an event type to the always-emit list.
    /// </summary>
    /// <param name="eventType">The event type to always emit.</param>
    public void AddAlwaysEmitEventType(string eventType)
    {
        if (string.IsNullOrEmpty(eventType)) throw new ArgumentException("Event type required.", nameof(eventType));
        _alwaysEmitEventTypes.Add(eventType);
    }

    private void SetupDefaultIntervals()
    {
        // Geology events - less frequent in cultural/political phases
        _minimumIntervals[("Erosion", "Geology")] = 1000;
        _minimumIntervals[("Deposition", "Geology")] = 1000;
        _minimumIntervals[("PlateUplift", "Geology")] = 10000;
        _minimumIntervals[("PlateCollision", "Geology")] = 10000;

        // Climate events - periodic
        _minimumIntervals[("MonsoonShift", "Climate")] = 100;
        _minimumIntervals[("DesertExpansion", "Climate")] = 500;

        // Species events - moderate frequency
        _minimumIntervals[("Mutation", "Species")] = 100;
        _minimumIntervals[("Migration", "Species")] = 50;

        // Language events - frequent in cultural phase
        _minimumIntervals[("SoundShift", "Language")] = 10;
        _minimumIntervals[("SemanticDrift", "Language")] = 5;
        _minimumIntervals[("Borrowing", "Language")] = 1;

        // Culture events
        _minimumIntervals[("TraitAdoption", "Culture")] = 10;

        // Settlement events
        _minimumIntervals[("PopulationGrowth", "Settlement")] = 5;
        _minimumIntervals[("PopulationDecline", "Settlement")] = 5;
    }
}
