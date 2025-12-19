using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Core.Services;

public sealed class OrthFormGenerator : IOrthFormGenerator
{
    private readonly ISoundChangeEngine _soundChangeEngine;

    public OrthFormGenerator(ISoundChangeEngine soundChangeEngine)
    {
        _soundChangeEngine = soundChangeEngine ?? throw new ArgumentNullException(nameof(soundChangeEngine));
    }

    public OrthForm Generate(
        Lexeme lexeme,
        string scriptId,
        CanonicalTick createdTick,
        IReadOnlyList<SoundChangeRule> rules)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));
        if (string.IsNullOrWhiteSpace(scriptId)) throw new ArgumentException("ScriptId cannot be null or whitespace.", nameof(scriptId));

        var baseForm = string.IsNullOrWhiteSpace(lexeme.AbstractPhonology)
            ? (lexeme.Gloss ?? string.Empty)
            : lexeme.AbstractPhonology;

        var normalizedScriptId = scriptId.Trim();
        var id = $"orth_{normalizedScriptId}_{lexeme.Id}".ToLowerInvariant();

        var effectiveRules = rules ?? Array.Empty<SoundChangeRule>();

        var surface = effectiveRules.Count == 0
            ? baseForm
            : _soundChangeEngine.ApplyRuleSet(baseForm, effectiveRules);

        var derivationChain = effectiveRules.Count == 0
            ? Array.Empty<string>()
            : effectiveRules.Select(r => r.Id).ToArray();

        var ipa = surface;

        return new OrthForm
        {
            Id = id,
            LexemeId = lexeme.Id,
            ScriptId = normalizedScriptId,
            Surface = surface,
            DerivationChain = derivationChain,
            CreatedTick = createdTick,
            Ipa = ipa
        };
    }
}
