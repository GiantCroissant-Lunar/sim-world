// <copyright file="TraceryEngine.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace SimWorld.Text.Tracery;

using System.Text.RegularExpressions;

/// <summary>
/// Tracery-based text generation engine that expands grammar rules deterministically.
/// </summary>
/// <remarks>
/// This implementation is designed for world-building text generation with:
/// <list type="bullet">
///   <item>Deterministic expansion via seeded random selection</item>
///   <item>Support for nested symbol expansion</item>
///   <item>Custom modifiers for text transformation</item>
///   <item>Integration with SimWorld's event sourcing architecture</item>
/// </list>
/// </remarks>
public sealed partial class TraceryEngine : ITraceryEngine
{
    private static readonly Regex SymbolPattern = GenerateSymbolRegex();

    private readonly Dictionary<string, Func<string, string>> _modifiers = new(StringComparer.OrdinalIgnoreCase);
    private readonly IGrammarRegistry _registry;
    private readonly int _maxDepth;

    /// <summary>
    /// Initializes a new instance of the <see cref="TraceryEngine"/> class.
    /// </summary>
    /// <param name="registry">The grammar registry to use.</param>
    /// <param name="maxDepth">Maximum recursion depth for symbol expansion.</param>
    public TraceryEngine(IGrammarRegistry registry, int maxDepth = 32)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _maxDepth = maxDepth;
        RegisterDefaultModifiers();
    }

    /// <inheritdoc/>
    public TraceryExpansionResult Expand(
        string grammarId,
        TracerySeed seed,
        IReadOnlyDictionary<string, string>? symbols = null)
    {
        ArgumentNullException.ThrowIfNull(grammarId);
        ArgumentNullException.ThrowIfNull(seed);

        var grammar = _registry.GetGrammar(grammarId);
        if (grammar == null)
        {
            return new TraceryExpansionResult
            {
                Text = string.Empty,
                GrammarId = grammarId,
                GrammarVersion = 0,
                Seed = seed,
                Error = $"Grammar '{grammarId}' not found",
            };
        }

        return ExpandInternal(grammar, "origin", seed, symbols);
    }

    /// <inheritdoc/>
    public TraceryExpansionResult ExpandRule(
        string grammarId,
        string ruleName,
        TracerySeed seed,
        IReadOnlyDictionary<string, string>? symbols = null)
    {
        ArgumentNullException.ThrowIfNull(grammarId);
        ArgumentNullException.ThrowIfNull(ruleName);
        ArgumentNullException.ThrowIfNull(seed);

        var grammar = _registry.GetGrammar(grammarId);
        if (grammar == null)
        {
            return new TraceryExpansionResult
            {
                Text = string.Empty,
                GrammarId = grammarId,
                GrammarVersion = 0,
                Seed = seed,
                Error = $"Grammar '{grammarId}' not found",
            };
        }

        return ExpandInternal(grammar, ruleName, seed, symbols);
    }

    /// <inheritdoc/>
    public TraceryExpansionResult ExpandRaw(
        IReadOnlyDictionary<string, IReadOnlyList<string>> rules,
        string startRule,
        TracerySeed seed)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(startRule);
        ArgumentNullException.ThrowIfNull(seed);

        var grammar = new TraceryGrammar
        {
            Id = "_raw_",
            Version = 1,
            Rules = rules,
        };

        return ExpandInternal(grammar, startRule, seed, null);
    }

    /// <inheritdoc/>
    public bool HasGrammar(string grammarId)
    {
        ArgumentNullException.ThrowIfNull(grammarId);
        return _registry.HasGrammar(grammarId);
    }

    [GeneratedRegex(@"#([^#]+)#", RegexOptions.Compiled)]
    private static partial Regex GenerateSymbolRegex();

    private static Random CreateSeededRandom(TracerySeed seed)
    {
        var hash = seed.ComputeHash();
        // Use the first 8 characters of the hex hash as an integer seed
        var intSeed = Convert.ToInt32(hash[..8], 16);
        return new Random(intSeed);
    }

    private void RegisterDefaultModifiers()
    {
        // Case modifiers
        _modifiers["s"] = Pluralize;
        _modifiers["ed"] = PastTense;
        _modifiers["ing"] = ProgressiveTense;
        _modifiers["a"] = AddIndefiniteArticle;
        _modifiers["capitalize"] = Capitalize;
        _modifiers["capitalizeAll"] = CapitalizeAll;
        _modifiers["uppercase"] = s => s.ToUpperInvariant();
        _modifiers["lowercase"] = s => s.ToLowerInvariant();

        // Custom modifiers for world-building
        _modifiers["possessive"] = MakePossessive;
        _modifiers["reverseWords"] = ReverseWords;
    }

    private TraceryExpansionResult ExpandInternal(
        TraceryGrammar grammar,
        string startRule,
        TracerySeed seed,
        IReadOnlyDictionary<string, string>? symbols)
    {
        var random = CreateSeededRandom(seed);
        var expansionTrace = new List<string>();

        // Merge in external symbols as single-option rules
        var rules = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in grammar.Rules)
        {
            rules[key] = value;
        }

        if (symbols != null)
        {
            foreach (var (key, value) in symbols)
            {
                rules[key] = [value];
            }
        }

        if (!rules.TryGetValue(startRule, out var startOptions) || startOptions.Count == 0)
        {
            return new TraceryExpansionResult
            {
                Text = string.Empty,
                GrammarId = grammar.Id,
                GrammarVersion = grammar.Version,
                Seed = seed,
                Error = $"Start rule '{startRule}' not found in grammar",
            };
        }

        var index = random.Next(startOptions.Count);
        var initial = startOptions[index];
        expansionTrace.Add($"{startRule} -> [{index}] {initial}");

        var text = ExpandText(initial, rules, random, expansionTrace, 0);

        return new TraceryExpansionResult
        {
            Text = text,
            GrammarId = grammar.Id,
            GrammarVersion = grammar.Version,
            Seed = seed,
            ExpansionTrace = expansionTrace,
        };
    }

    private string ExpandText(
        string input,
        Dictionary<string, IReadOnlyList<string>> rules,
        Random random,
        List<string> trace,
        int depth)
    {
        if (depth > _maxDepth)
        {
            return $"[MAX_DEPTH_EXCEEDED:{input}]";
        }

        return SymbolPattern.Replace(input, match =>
        {
            var symbolWithModifiers = match.Groups[1].Value;
            return ExpandSymbol(symbolWithModifiers, rules, random, trace, depth);
        });
    }

    private string ExpandSymbol(
        string symbolWithModifiers,
        Dictionary<string, IReadOnlyList<string>> rules,
        Random random,
        List<string> trace,
        int depth)
    {
        // Parse symbol and modifiers: symbol.modifier1.modifier2
        var parts = symbolWithModifiers.Split('.');
        var symbol = parts[0];
        var modifiers = parts.Skip(1).ToArray();

        // Resolve the symbol
        string result;
        if (rules.TryGetValue(symbol, out var options) && options.Count > 0)
        {
            var index = random.Next(options.Count);
            result = options[index];
            trace.Add($"{symbol} -> [{index}] {result}");

            // Recursively expand the result
            result = ExpandText(result, rules, random, trace, depth + 1);
        }
        else
        {
            result = $"[UNKNOWN:{symbol}]";
            trace.Add($"{symbol} -> [UNKNOWN]");
        }

        // Apply modifiers in order
        foreach (var modifier in modifiers)
        {
            if (_modifiers.TryGetValue(modifier, out var modifierFunc))
            {
                result = modifierFunc(result);
            }
            else
            {
                result = $"[UNKNOWN_MODIFIER:{modifier}({result})]";
            }
        }

        return result;
    }

    #region Default Modifiers

    private static string Pluralize(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return word;
        }

        // Simple English pluralization rules
        if (word.EndsWith("s", StringComparison.OrdinalIgnoreCase) ||
            word.EndsWith("x", StringComparison.OrdinalIgnoreCase) ||
            word.EndsWith("z", StringComparison.OrdinalIgnoreCase) ||
            word.EndsWith("ch", StringComparison.OrdinalIgnoreCase) ||
            word.EndsWith("sh", StringComparison.OrdinalIgnoreCase))
        {
            return word + "es";
        }

        if (word.EndsWith("y", StringComparison.OrdinalIgnoreCase) && word.Length > 1)
        {
            var secondLast = word[^2];
            if (!"aeiouAEIOU".Contains(secondLast, StringComparison.Ordinal))
            {
                return word[..^1] + "ies";
            }
        }

        return word + "s";
    }

    private static string PastTense(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return word;
        }

        if (word.EndsWith("e", StringComparison.OrdinalIgnoreCase))
        {
            return word + "d";
        }

        if (word.EndsWith("y", StringComparison.OrdinalIgnoreCase) && word.Length > 1)
        {
            var secondLast = word[^2];
            if (!"aeiouAEIOU".Contains(secondLast, StringComparison.Ordinal))
            {
                return word[..^1] + "ied";
            }
        }

        return word + "ed";
    }

    private static string ProgressiveTense(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return word;
        }

        if (word.EndsWith("ie", StringComparison.OrdinalIgnoreCase))
        {
            return word[..^2] + "ying";
        }

        if (word.EndsWith("e", StringComparison.OrdinalIgnoreCase) && !word.EndsWith("ee", StringComparison.OrdinalIgnoreCase))
        {
            return word[..^1] + "ing";
        }

        return word + "ing";
    }

    private static string AddIndefiniteArticle(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return word;
        }

        var firstChar = char.ToLowerInvariant(word[0]);
        return "aeiou".Contains(firstChar, StringComparison.Ordinal)
            ? "an " + word
            : "a " + word;
    }

    private static string Capitalize(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return word;
        }

        return char.ToUpperInvariant(word[0]) + word[1..];
    }

    private static string CapitalizeAll(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        return string.Join(' ', text.Split(' ').Select(Capitalize));
    }

    private static string MakePossessive(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return word;
        }

        return word.EndsWith("s", StringComparison.OrdinalIgnoreCase)
            ? word + "'"
            : word + "'s";
    }

    private static string ReverseWords(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        return string.Join(' ', text.Split(' ').Reverse());
    }

    #endregion
}
