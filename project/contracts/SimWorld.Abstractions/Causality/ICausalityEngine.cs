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

    /// <summary>
    /// Computes the depth of the causal chain for the specified event.
    /// </summary>
    /// <param name="evt">The event to compute depth for.</param>
    /// <param name="eventLookup">Function to look up events by ID for chain traversal.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The depth of the causal chain (0 for events with no causal parent,
    /// 1 for events directly caused by another event, etc.).
    /// </returns>
    Task<int> GetChainDepthAsync(
        WorldEvent evt,
        Func<string, CancellationToken, Task<WorldEvent?>> eventLookup,
        CancellationToken ct = default);

    /// <summary>
    /// Traverses the causal chain upstream from the specified event.
    /// </summary>
    /// <param name="evt">The event to start traversal from.</param>
    /// <param name="eventLookup">Function to look up events by ID for chain traversal.</param>
    /// <param name="maxDepth">Maximum depth to traverse (default: 100).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// An ordered list of events in the causal chain, starting from the immediate
    /// cause and ending at the root cause (event with no causal parent).
    /// </returns>
    Task<IReadOnlyList<WorldEvent>> GetCausalChainAsync(
        WorldEvent evt,
        Func<string, CancellationToken, Task<WorldEvent?>> eventLookup,
        int maxDepth = 100,
        CancellationToken ct = default);
}
