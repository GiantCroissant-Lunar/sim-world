// <copyright file="CultureVoice.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace SimWorld.Text.Tracery;

/// <summary>
/// Default implementation of culture voice that wraps a profile
/// and provides grammar lookups.
/// </summary>
public sealed class CultureVoice : ICultureVoice
{
    private readonly Dictionary<string, TraceryGrammar> _voiceGrammars = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="CultureVoice"/> class.
    /// </summary>
    /// <param name="profile">The culture voice profile.</param>
    public CultureVoice(CultureVoiceProfile profile)
    {
        Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        CultureId = profile.CultureId;
    }

    /// <inheritdoc/>
    public string CultureId { get; }

    /// <inheritdoc/>
    public CultureVoiceProfile Profile { get; }

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, TraceryGrammar> GetVoiceGrammars() => _voiceGrammars;

    /// <inheritdoc/>
    public string? GetGrammarIdForNarrativeType(string narrativeType)
    {
        ArgumentNullException.ThrowIfNull(narrativeType);
        return Profile.NarrativeGrammars.TryGetValue(narrativeType, out var grammarId) ? grammarId : null;
    }

    /// <summary>
    /// Registers a grammar for this voice.
    /// </summary>
    /// <param name="narrativeType">The narrative type this grammar handles.</param>
    /// <param name="grammar">The grammar definition.</param>
    public void RegisterVoiceGrammar(string narrativeType, TraceryGrammar grammar)
    {
        ArgumentNullException.ThrowIfNull(narrativeType);
        ArgumentNullException.ThrowIfNull(grammar);
        _voiceGrammars[narrativeType] = grammar;
    }
}
