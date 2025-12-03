using System.Collections.Generic;
using SimWorld.Abstractions.Language.Models;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Defines a rule-based sound change engine that operates on phonological strings.
/// </summary>
public interface ISoundChangeEngine
{
    /// <summary>
    /// Applies a single sound change rule to an input phonological string.
    /// </summary>
    /// <param name="input">Input phonological representation (e.g., abstract form of a lexeme).</param>
    /// <param name="rule">Sound change rule to apply.</param>
    /// <returns>The transformed phonological string after applying the rule.</returns>
    string ApplyRule(string input, SoundChangeRule rule);

    /// <summary>
    /// Applies an ordered set of sound change rules to an input phonological string.
    /// </summary>
    /// <param name="input">Input phonological representation.</param>
    /// <param name="rules">Ordered list of rules to apply.</param>
    /// <returns>The transformed phonological string after applying all rules.</returns>
    string ApplyRuleSet(string input, IReadOnlyList<SoundChangeRule> rules);

    /// <summary>
    /// Determines whether a rule matches anywhere in the given input.
    /// </summary>
    /// <param name="input">Input phonological representation.</param>
    /// <param name="rule">Rule to test against the input.</param>
    /// <returns><c>true</c> if the rule matches at least once; otherwise <c>false</c>.</returns>
    bool RuleMatches(string input, SoundChangeRule rule);

    /// <summary>
    /// Gets zero-based character positions where the rule matches the input.
    /// </summary>
    /// <param name="input">Input phonological representation.</param>
    /// <param name="rule">Rule to test against the input.</param>
    /// <returns>A read-only list of match start positions within <paramref name="input"/>.</returns>
    IReadOnlyList<int> GetMatchPositions(string input, SoundChangeRule rule);
}
