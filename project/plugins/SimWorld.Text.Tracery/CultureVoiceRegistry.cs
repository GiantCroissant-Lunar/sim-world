// <copyright file="CultureVoiceRegistry.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace SimWorld.Text.Tracery;

using System.Collections.Concurrent;

/// <summary>
/// Registry for culture voice profiles that defines culture-specific narrative styles.
/// </summary>
/// <remarks>
/// Supports RFC-006's cultural differentiation by providing distinct narrative
/// voices for different cultures, allowing the same events to be described
/// differently based on the observer's cultural perspective.
/// </remarks>
public sealed class CultureVoiceRegistry : ICultureVoiceRegistry
{
    private readonly ConcurrentDictionary<string, ICultureVoice> _voices = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lazy<ICultureVoice> _defaultVoice;

    /// <summary>
    /// Initializes a new instance of the <see cref="CultureVoiceRegistry"/> class.
    /// </summary>
    public CultureVoiceRegistry()
    {
        _defaultVoice = new Lazy<ICultureVoice>(CreateDefaultVoice);
    }

    /// <inheritdoc/>
    public ICultureVoice? GetVoice(string cultureId)
    {
        ArgumentNullException.ThrowIfNull(cultureId);
        return _voices.TryGetValue(cultureId, out var voice) ? voice : null;
    }

    /// <inheritdoc/>
    public void RegisterVoice(ICultureVoice voice)
    {
        ArgumentNullException.ThrowIfNull(voice);
        _voices[voice.CultureId] = voice;
    }

    /// <inheritdoc/>
    public ICultureVoice GetDefaultVoice() => _defaultVoice.Value;

    /// <inheritdoc/>
    public IReadOnlyList<string> ListCultureIds() => _voices.Keys.ToList().AsReadOnly();

    /// <inheritdoc/>
    public bool HasVoice(string cultureId)
    {
        ArgumentNullException.ThrowIfNull(cultureId);
        return _voices.ContainsKey(cultureId);
    }

    /// <summary>
    /// Registers a voice from a profile definition.
    /// </summary>
    /// <param name="profile">The culture voice profile.</param>
    public void RegisterFromProfile(CultureVoiceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var voice = new CultureVoice(profile);
        RegisterVoice(voice);
    }

    private static ICultureVoice CreateDefaultVoice()
    {
        var defaultProfile = new CultureVoiceProfile
        {
            CultureId = "_default_",
            SyntaxStyle = SyntaxStyle.Balanced,
            PreferredMetaphors = [],
            Formality = 0.5,
            EmphasisTopics = [],
            NarrativeGrammars = new Dictionary<string, string>(),
        };

        return new CultureVoice(defaultProfile);
    }
}
