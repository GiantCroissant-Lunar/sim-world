using SimWorld.Abstractions.Readers;

namespace SimWorld.Abstractions.Causality;

/// <summary>
/// Engine that evaluates causality rules to determine when events trigger other events.
/// See RFC-010 for the cross-layer causality specification.
/// </summary>
public interface ICausalityEngine
{
    /// <summary>
    /// Evaluate an event and return any triggered events based on causality rules.
    /// </summary>
    /// <param name="trigger">The triggering event to evaluate.</param>
    /// <param name="worldState">Current world state for condition evaluation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of events triggered by the causality rules.</returns>
    Task<IReadOnlyList<TriggeredEvent>> EvaluateAsync(
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct = default);

    /// <summary>
    /// Get all rules that could potentially trigger from a specific event type.
    /// </summary>
    /// <param name="eventType">The event type to look up rules for.</param>
    /// <returns>List of causality rules that trigger on this event type.</returns>
    IReadOnlyList<CausalityRule> GetRulesForEventType(string eventType);

    /// <summary>
    /// Get all registered causality rules.
    /// </summary>
    IReadOnlyList<CausalityRule> GetAllRules();

    /// <summary>
    /// Add a custom causality rule.
    /// </summary>
    /// <param name="rule">The rule to add.</param>
    void AddRule(CausalityRule rule);

    /// <summary>
    /// Remove a causality rule by ID.
    /// </summary>
    /// <param name="ruleId">The ID of the rule to remove.</param>
    /// <returns>True if the rule was removed, false if not found.</returns>
    bool RemoveRule(string ruleId);

    /// <summary>
    /// Enable or disable a causality rule.
    /// </summary>
    /// <param name="ruleId">The ID of the rule.</param>
    /// <param name="enabled">Whether the rule should be enabled.</param>
    /// <returns>True if the rule was found and updated.</returns>
    bool SetRuleEnabled(string ruleId, bool enabled);
}
