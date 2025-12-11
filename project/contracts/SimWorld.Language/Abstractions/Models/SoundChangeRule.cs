using System;

namespace SimWorld.Language.Abstractions.Models;

/// <summary>
/// Domain model for a historical sound change rule.
/// </summary>
public sealed record SoundChangeRule
{
    /// <summary>
    /// Unique identifier for the sound change rule.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human-readable name of the rule (e.g., "Palatalization").
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Target pattern in linguistic notation (e.g., "k").
    /// </summary>
    public required string Pattern { get; init; }

    /// <summary>
    /// Replacement string in linguistic notation (e.g., "t").
    /// </summary>
    public required string Replacement { get; init; }

    /// <summary>
    /// Optional environment before the target (e.g., "V" or null for any).
    /// </summary>
    public string? EnvironmentBefore { get; init; }

    /// <summary>
    /// Optional environment after the target (e.g., "[ie]" or "#" for word boundary).
    /// </summary>
    public string? EnvironmentAfter { get; init; }

    /// <summary>
    /// Optional required era for the rule to apply (e.g., "Classical").
    /// </summary>
    public string? RequiredEra { get; init; }

    /// <summary>
    /// Optional required language family (e.g., "Elvish").
    /// </summary>
    public string? RequiredFamily { get; init; }

    /// <summary>
    /// Probability that the rule applies (0.0 - 1.0).
    /// </summary>
    public double Probability { get; init; } = 1.0;

    /// <summary>
    /// Human-readable rule notation of the form
    /// "pattern → replacement / envBefore _ envAfter".
    /// </summary>
    public string Notation
    {
        get
        {
            var before = string.IsNullOrWhiteSpace(EnvironmentBefore) ? "_" : EnvironmentBefore;
            var after = string.IsNullOrWhiteSpace(EnvironmentAfter) ? "_" : EnvironmentAfter;
            return $"{Pattern} → {Replacement} / {before} _ {after}";
        }
    }

    /// <summary>
    /// True when this rule applies deterministically (probability ~ 1.0).
    /// </summary>
    public bool IsCertain => Math.Abs(Probability - 1.0) < 1e-9;
}
