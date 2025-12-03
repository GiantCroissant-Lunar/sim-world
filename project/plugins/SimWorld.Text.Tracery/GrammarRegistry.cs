// <copyright file="GrammarRegistry.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace SimWorld.Text.Tracery;

using System.Collections.Concurrent;

/// <summary>
/// In-memory registry for Tracery grammar definitions with versioning support.
/// </summary>
/// <remarks>
/// Supports grammar inheritance (parent grammars) and multi-version storage
/// for migration scenarios as described in RFC-011.
/// </remarks>
public sealed class GrammarRegistry : IGrammarRegistry
{
    private readonly ConcurrentDictionary<string, SortedList<int, TraceryGrammar>> _grammars = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public TraceryGrammar? GetGrammar(string grammarId, int? version = null)
    {
        ArgumentNullException.ThrowIfNull(grammarId);

        if (!_grammars.TryGetValue(grammarId, out var versions) || versions.Count == 0)
        {
            return null;
        }

        if (version.HasValue)
        {
            return versions.TryGetValue(version.Value, out var grammar) ? grammar : null;
        }

        // Return latest version
        return versions.Values[^1];
    }

    /// <inheritdoc/>
    public void RegisterGrammar(TraceryGrammar grammar)
    {
        ArgumentNullException.ThrowIfNull(grammar);

        var versions = _grammars.GetOrAdd(grammar.Id, _ => new SortedList<int, TraceryGrammar>());

        lock (versions)
        {
            versions[grammar.Version] = grammar;
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<TraceryGrammar> GetGrammarsForLayer(string domainLayer)
    {
        ArgumentNullException.ThrowIfNull(domainLayer);

        return _grammars.Values
            .Select(versions => versions.Values.LastOrDefault())
            .Where(g => g != null && string.Equals(g.DomainLayer, domainLayer, StringComparison.OrdinalIgnoreCase))
            .Cast<TraceryGrammar>()
            .ToList()
            .AsReadOnly();
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> ListGrammarIds()
    {
        return _grammars.Keys.ToList().AsReadOnly();
    }

    /// <inheritdoc/>
    public bool HasGrammar(string grammarId)
    {
        ArgumentNullException.ThrowIfNull(grammarId);
        return _grammars.ContainsKey(grammarId);
    }

    /// <inheritdoc/>
    public bool RemoveGrammar(string grammarId)
    {
        ArgumentNullException.ThrowIfNull(grammarId);
        return _grammars.TryRemove(grammarId, out _);
    }

    /// <inheritdoc/>
    public IReadOnlyList<TraceryGrammar> GetGrammarVersions(string grammarId)
    {
        ArgumentNullException.ThrowIfNull(grammarId);

        if (!_grammars.TryGetValue(grammarId, out var versions))
        {
            return [];
        }

        return versions.Values.ToList().AsReadOnly();
    }

    /// <summary>
    /// Gets a merged grammar that includes rules from parent grammars.
    /// </summary>
    /// <param name="grammarId">The grammar ID to resolve.</param>
    /// <returns>A merged grammar with inherited rules, or null if not found.</returns>
    public TraceryGrammar? GetMergedGrammar(string grammarId)
    {
        ArgumentNullException.ThrowIfNull(grammarId);

        var grammar = GetGrammar(grammarId);
        if (grammar == null)
        {
            return null;
        }

        if (string.IsNullOrEmpty(grammar.ParentGrammarId))
        {
            return grammar;
        }

        // Build inheritance chain
        var chain = new List<TraceryGrammar> { grammar };
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { grammarId };

        var currentParentId = grammar.ParentGrammarId;
        while (!string.IsNullOrEmpty(currentParentId) && !visited.Contains(currentParentId))
        {
            visited.Add(currentParentId);
            var parent = GetGrammar(currentParentId);
            if (parent == null)
            {
                break;
            }

            chain.Add(parent);
            currentParentId = parent.ParentGrammarId;
        }

        // Merge rules from parent to child (child rules override parent)
        var mergedRules = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        for (var i = chain.Count - 1; i >= 0; i--)
        {
            foreach (var (key, value) in chain[i].Rules)
            {
                mergedRules[key] = value;
            }
        }

        return grammar with { Rules = mergedRules };
    }
}
