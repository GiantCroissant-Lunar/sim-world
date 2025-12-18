namespace SimWorld.Abstractions.Causality;

/// <summary>
/// Categories of causality rules based on the domain layers involved.
/// </summary>
public enum CausalityCategory
{
    /// <summary>
    /// Environmental causality: Geology → Climate, Climate → Species.
    /// </summary>
    Environmental,

    /// <summary>
    /// Ecological causality: Species → Species, Species → Culture.
    /// </summary>
    Ecological,

    /// <summary>
    /// Social causality: Culture → Political, Political → Language.
    /// </summary>
    Social,

    /// <summary>
    /// Catastrophic causality: Cataclysm → Everything.
    /// </summary>
    Catastrophic
}

/// <summary>
/// A rule that determines when one event triggers another across domain layers.
/// See RFC-010 for the cross-layer causality specification.
/// </summary>
public sealed record CausalityRule
{
    /// <summary>
    /// Unique identifier for this rule.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human-readable name for this rule.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The event type that triggers this rule.
    /// </summary>
    public required string TriggerEventType { get; init; }

    /// <summary>
    /// The domain layer of the trigger event.
    /// </summary>
    public required string TriggerDomainLayer { get; init; }

    /// <summary>
    /// Optional condition expression for when the rule should fire.
    /// Uses Microsoft.RulesEngine expression syntax.
    /// Example: "payload.rainfallChange &lt; -300 AND affectedRegion.population &gt; 1000"
    /// </summary>
    public string? TriggerCondition { get; init; }

    /// <summary>
    /// The event type that is triggered/emitted when this rule fires.
    /// </summary>
    public required string EffectEventType { get; init; }

    /// <summary>
    /// The domain layer of the effect event.
    /// </summary>
    public required string EffectDomainLayer { get; init; }

    /// <summary>
    /// Probability (0.0 to 1.0) that this rule fires when conditions are met.
    /// </summary>
    public required float Probability { get; init; }

    /// <summary>
    /// Number of simulation ticks to delay before the effect event is emitted.
    /// </summary>
    public required int DelayTicks { get; init; }

    /// <summary>
    /// Maximum depth of the causal chain before this rule stops propagating.
    /// Prevents infinite cascades.
    /// </summary>
    public required int MaxPropagationDepth { get; init; }

    /// <summary>
    /// Category of this causality rule.
    /// </summary>
    public required CausalityCategory Category { get; init; }

    /// <summary>
    /// Optional description of the rule for documentation.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Whether this rule is currently enabled.
    /// </summary>
    public bool IsEnabled { get; init; } = true;
}
