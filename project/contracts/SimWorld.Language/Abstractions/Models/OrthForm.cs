using System;
using System.Collections.Generic;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Language.Abstractions.Models;

/// <summary>
/// Domain model for a Latin-style surface form of a lexeme.
/// </summary>
public sealed record OrthForm
{
    /// <summary>
    /// Unique identifier for the orthographic form.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// ID of the lexeme this orthographic form represents.
    /// </summary>
    public required string LexemeId { get; init; }

    /// <summary>
    /// ID of the script this orthographic form uses (e.g., "latin", "runic").
    /// </summary>
    public required string ScriptId { get; init; }

    /// <summary>
    /// Surface form of the word in this script (e.g., "linvaar").
    /// </summary>
    public required string Surface { get; init; }

    /// <summary>
    /// List of sound change rule IDs applied to create this form.
    /// </summary>
    public IReadOnlyList<string> DerivationChain { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Simulation tick when this orthographic form was created.
    /// </summary>
    public required CanonicalTick CreatedTick { get; init; }

    /// <summary>
    /// IPA transcription of the pronunciation (e.g., "/linva:r/").
    /// May be null when pronunciation is unknown.
    /// </summary>
    public string? Ipa { get; init; }

    /// <summary>
    /// Normalized IPA representation, always wrapped in forward slashes,
    /// or null when IPA is not provided.
    /// </summary>
    public string? NormalizedIpa =>
        string.IsNullOrWhiteSpace(Ipa)
            ? null
            : $"/{Ipa.Trim().Trim('/')}/";
}
