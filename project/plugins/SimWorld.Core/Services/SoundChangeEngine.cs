using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Core.Services;

/// <summary>
/// Default implementation of <see cref="ISoundChangeEngine"/> using regular expressions
/// over simple phonological strings.
/// </summary>
public sealed class SoundChangeEngine : ISoundChangeEngine
{
    private readonly Random _random;
    private readonly ConcurrentDictionary<string, Regex> _regexCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SoundChangeEngine"/> class
    /// using a time-based random seed.
    /// </summary>
    public SoundChangeEngine()
        : this(new Random())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SoundChangeEngine"/> class
    /// with a user-supplied <see cref="Random"/> for deterministic testing.
    /// </summary>
    /// <param name="random">Random number generator used for probabilistic rules.</param>
    public SoundChangeEngine(Random random)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
    }

    /// <inheritdoc />
    public string ApplyRule(string input, SoundChangeRule rule)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));
        if (rule is null) throw new ArgumentNullException(nameof(rule));

        var regex = GetOrCreateRegex(rule);

        // Probability of 0 => never apply, probability >= 1 => always apply
        if (rule.Probability <= 0)
        {
            return input;
        }

        if (rule.Probability >= 1.0 - 1e-9)
        {
            return regex.Replace(input, rule.Replacement);
        }

        // For intermediate probabilities, decide per match whether to apply.
        return regex.Replace(input, match =>
        {
            var roll = _random.NextDouble();
            return roll <= rule.Probability ? rule.Replacement : match.Value;
        });
    }

    /// <inheritdoc />
    public string ApplyRuleSet(string input, IReadOnlyList<SoundChangeRule> rules)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));
        if (rules is null) throw new ArgumentNullException(nameof(rules));

        var current = input;
        foreach (var rule in rules)
        {
            current = ApplyRule(current, rule);
        }

        return current;
    }

    /// <inheritdoc />
    public bool RuleMatches(string input, SoundChangeRule rule)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));
        if (rule is null) throw new ArgumentNullException(nameof(rule));

        var regex = GetOrCreateRegex(rule);
        return regex.IsMatch(input);
    }

    /// <inheritdoc />
    public IReadOnlyList<int> GetMatchPositions(string input, SoundChangeRule rule)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));
        if (rule is null) throw new ArgumentNullException(nameof(rule));

        var regex = GetOrCreateRegex(rule);
        var matches = regex.Matches(input);
        var positions = new List<int>(matches.Count);

        foreach (Match match in matches)
        {
            if (match.Success)
            {
                positions.Add(match.Index);
            }
        }

        return positions;
    }

    private Regex GetOrCreateRegex(SoundChangeRule rule)
    {
        var key = BuildCacheKey(rule);
        return _regexCache.GetOrAdd(key, _ => BuildRegex(rule));
    }

    private static string BuildCacheKey(SoundChangeRule rule)
    {
        return string.Join("|", rule.Pattern, rule.EnvironmentBefore ?? string.Empty, rule.EnvironmentAfter ?? string.Empty);
    }

    private static Regex BuildRegex(SoundChangeRule rule)
    {
        var pattern = ConvertNotationToRegex(rule.Pattern);
        var before = string.IsNullOrWhiteSpace(rule.EnvironmentBefore) ? null : ConvertNotationToRegex(rule.EnvironmentBefore);
        var after = string.IsNullOrWhiteSpace(rule.EnvironmentAfter) ? null : ConvertNotationToRegex(rule.EnvironmentAfter);

        var fullPattern = "";

        if (!string.IsNullOrEmpty(before))
        {
            fullPattern += "(?<=" + before + ")";
        }

        fullPattern += "(" + pattern + ")";

        if (!string.IsNullOrEmpty(after))
        {
            fullPattern += "(?=" + after + ")";
        }

        return new Regex(fullPattern, RegexOptions.CultureInvariant | RegexOptions.Compiled);
    }

    /// <summary>
    /// Converts a simple linguistic notation pattern into a .NET regular expression.
    /// </summary>
    /// <remarks>
    /// Current support is intentionally conservative:
    /// <list type="bullet">
    /// <item><description><c>V</c> expands to <c>[aeiou]</c> (vowel)</description></item>
    /// <item><description><c>C</c> expands to <c>[^aeiou]</c> (consonant)</description></item>
    /// <item><description><c>#</c> expands to <c>\b</c> (word boundary)</description></item>
    /// <item><description>Existing character classes like <c>[ie]</c> are preserved.</description></item>
    /// </list>
    /// The input is otherwise treated as a regular expression; callers can use
    /// full .NET regex syntax when needed.
    /// </remarks>
    private static string ConvertNotationToRegex(string notation)
    {
        if (notation is null) throw new ArgumentNullException(nameof(notation));

        var regex = notation
            .Replace("#", "\\b")
            .Replace("V", "[aeiou]")
            .Replace("C", "[^aeiou]");

        return regex;
    }
}
