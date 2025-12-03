// <copyright file="EventNarrativeRenderer.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace SimWorld.Text.Tracery;

using System.Text;
using System.Text.Json;
using SimWorld.Abstractions;

/// <summary>
/// Renders world events and causal chains into human-readable prose using Tracery.
/// </summary>
/// <remarks>
/// Integrates with RFC-010's causal chain system to generate narrative text
/// from event data, supporting culture-specific voices and detail levels.
/// </remarks>
public sealed class EventNarrativeRenderer : INarrativeRenderer
{
    private readonly ITraceryEngine _engine;
    private readonly IGrammarRegistry _registry;
    private readonly ICultureVoiceRegistry? _voiceRegistry;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventNarrativeRenderer"/> class.
    /// </summary>
    /// <param name="engine">The Tracery engine for grammar expansion.</param>
    /// <param name="registry">The grammar registry containing narrative grammars.</param>
    /// <param name="voiceRegistry">Optional culture voice registry for culture-specific narration.</param>
    public EventNarrativeRenderer(
        ITraceryEngine engine,
        IGrammarRegistry registry,
        ICultureVoiceRegistry? voiceRegistry = null)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _voiceRegistry = voiceRegistry;
    }

    /// <inheritdoc/>
    public NarrativeResult RenderEvent(WorldEvent evt, NarrativeContext context)
    {
        ArgumentNullException.ThrowIfNull(evt);
        ArgumentNullException.ThrowIfNull(context);

        var expansions = new List<TraceryExpansionResult>();
        var symbols = BuildEventSymbols(evt);

        // Select grammar based on domain layer and event type
        var grammarId = SelectEventGrammar(evt, context.ObserverCultureId);
        var ruleName = SelectEventRule(evt, context.DetailLevel);

        var result = _engine.ExpandRule(grammarId, ruleName, context.Seed, symbols);
        expansions.Add(result);

        if (!result.IsSuccess)
        {
            return new NarrativeResult
            {
                Text = $"[Error rendering {evt.EventType}: {result.Error}]",
                ObserverCultureId = context.ObserverCultureId,
                DetailLevel = context.DetailLevel,
                Expansions = expansions,
                Error = result.Error,
            };
        }

        var text = result.Text;

        // Apply culture voice if specified
        if (context.ObserverCultureId != null && _voiceRegistry != null)
        {
            var voice = _voiceRegistry.GetVoice(context.ObserverCultureId);
            if (voice != null)
            {
                text = ApplyCultureVoice(text, voice, context);
            }
        }

        return new NarrativeResult
        {
            Text = text,
            ObserverCultureId = context.ObserverCultureId,
            DetailLevel = context.DetailLevel,
            Expansions = expansions,
        };
    }

    /// <inheritdoc/>
    public NarrativeResult RenderCausalChain(
        IReadOnlyList<WorldEvent> chain,
        NarrativeContext context)
    {
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentNullException.ThrowIfNull(context);

        if (chain.Count == 0)
        {
            return new NarrativeResult
            {
                Text = string.Empty,
                DetailLevel = context.DetailLevel,
                Expansions = [],
            };
        }

        var expansions = new List<TraceryExpansionResult>();
        var narrative = new StringBuilder();

        // Render each event in the chain
        for (var i = 0; i < chain.Count; i++)
        {
            var evt = chain[i];
            var eventResult = RenderEvent(evt, context);
            expansions.AddRange(eventResult.Expansions);

            if (i > 0)
            {
                narrative.Append(GetCausalConnector(chain[i - 1], evt, context));
            }

            narrative.Append(eventResult.Text);
        }

        return new NarrativeResult
        {
            Text = narrative.ToString(),
            ObserverCultureId = context.ObserverCultureId,
            DetailLevel = context.DetailLevel,
            Expansions = expansions,
        };
    }

    /// <inheritdoc/>
    public NarrativeResult RenderChronicle(
        string entityId,
        IReadOnlyList<WorldEvent> relevantEvents,
        NarrativeContext context)
    {
        ArgumentNullException.ThrowIfNull(entityId);
        ArgumentNullException.ThrowIfNull(relevantEvents);
        ArgumentNullException.ThrowIfNull(context);

        var expansions = new List<TraceryExpansionResult>();
        var chronicle = new StringBuilder();

        // Group events by domain layer for organization
        var eventsByLayer = relevantEvents
            .GroupBy(e => e.DomainLayer)
            .OrderBy(g => GetLayerOrder(g.Key));

        foreach (var layerGroup in eventsByLayer)
        {
            // Add section header
            var headerSymbols = new Dictionary<string, string>
            {
                ["domain_layer"] = layerGroup.Key,
                ["entity_id"] = entityId,
                ["event_count"] = layerGroup.Count().ToString(),
            };

            var headerResult = _engine.ExpandRule("narrative/generic", "chronicle_section_header", context.Seed, headerSymbols);
            expansions.Add(headerResult);

            if (headerResult.IsSuccess)
            {
                chronicle.AppendLine(headerResult.Text);
                chronicle.AppendLine();
            }

            // Render events in this layer
            foreach (var evt in layerGroup.OrderBy(e => e.Tick))
            {
                var eventResult = RenderEvent(evt, context);
                expansions.AddRange(eventResult.Expansions);
                chronicle.AppendLine($"  • {eventResult.Text}");
            }

            chronicle.AppendLine();
        }

        return new NarrativeResult
        {
            Text = chronicle.ToString().TrimEnd(),
            ObserverCultureId = context.ObserverCultureId,
            DetailLevel = context.DetailLevel,
            Expansions = expansions,
        };
    }

    /// <inheritdoc/>
    public bool HasGrammarForEventType(string eventType)
    {
        ArgumentNullException.ThrowIfNull(eventType);

        // Check for specific event grammar
        var specificGrammarId = $"narrative/events/{eventType.ToLowerInvariant()}";
        if (_registry.HasGrammar(specificGrammarId))
        {
            return true;
        }

        // Check if generic narrative grammar has the event type rule
        var genericGrammar = _registry.GetGrammar("narrative/generic");
        return genericGrammar?.Rules.ContainsKey($"narrative_{eventType.ToLowerInvariant()}") ?? false;
    }

    private static Dictionary<string, string> BuildEventSymbols(WorldEvent evt)
    {
        var symbols = new Dictionary<string, string>
        {
            ["event_type"] = evt.EventType,
            ["domain_layer"] = evt.DomainLayer,
            ["entity_type"] = evt.EntityType,
            ["entity_id"] = evt.EntityId,
            ["tick"] = evt.Tick.ToString(),
        };

        // Add causal chain info if present
        if (evt.CausalChainId != null)
        {
            symbols["causal_chain_id"] = evt.CausalChainId;
        }

        if (evt.CausalEventId != null)
        {
            symbols["causal_parent_id"] = evt.CausalEventId;
        }

        // Extract payload fields as symbols
        if (evt.Payload != null)
        {
            ExtractPayloadSymbols(evt.Payload, symbols, "payload");
        }

        return symbols;
    }

    private static void ExtractPayloadSymbols(
        JsonDocument payload,
        Dictionary<string, string> symbols,
        string prefix)
    {
        foreach (var property in payload.RootElement.EnumerateObject())
        {
            var key = $"{prefix}_{property.Name}";
            symbols[key] = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                JsonValueKind.Number => property.Value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => property.Value.GetRawText(),
            };
        }
    }

    private string SelectEventGrammar(WorldEvent evt, string? cultureId)
    {
        // Try culture-specific grammar
        if (cultureId != null)
        {
            var cultureGrammarId = $"narrative/culture/{cultureId}/{evt.DomainLayer.ToLowerInvariant()}";
            if (_registry.HasGrammar(cultureGrammarId))
            {
                return cultureGrammarId;
            }
        }

        // Try domain-specific grammar
        var domainGrammarId = $"narrative/{evt.DomainLayer.ToLowerInvariant()}";
        if (_registry.HasGrammar(domainGrammarId))
        {
            return domainGrammarId;
        }

        // Fall back to generic
        return "narrative/generic";
    }

    private static string SelectEventRule(WorldEvent evt, NarrativeDetail detail)
    {
        var baseRule = $"narrative_{evt.DomainLayer.ToLowerInvariant()}_{evt.EventType.ToLowerInvariant()}";

        return detail switch
        {
            NarrativeDetail.Minimal => $"summary_{evt.DomainLayer.ToLowerInvariant()}",
            NarrativeDetail.Chronicle => $"chronicle_{evt.DomainLayer.ToLowerInvariant()}",
            _ => baseRule,
        };
    }

    private string ApplyCultureVoice(string text, ICultureVoice voice, NarrativeContext context)
    {
        var voiceGrammars = voice.GetVoiceGrammars();
        if (voiceGrammars.Count == 0)
        {
            return text;
        }

        // Load voice grammars temporarily
        foreach (var grammar in voiceGrammars.Values)
        {
            _registry.RegisterGrammar(grammar);
        }

        // Apply voice transformation
        var voiceGrammarId = voice.GetGrammarIdForNarrativeType("voice_transform");
        if (voiceGrammarId != null && _registry.HasGrammar(voiceGrammarId))
        {
            var symbols = new Dictionary<string, string>
            {
                ["original_text"] = text,
                ["formality"] = voice.Profile.Formality.ToString("F2"),
                ["syntax_style"] = voice.Profile.SyntaxStyle.ToString(),
            };

            var result = _engine.ExpandRule(voiceGrammarId, "transform", context.Seed, symbols);
            if (result.IsSuccess)
            {
                return result.Text;
            }
        }

        return text;
    }

    private string GetCausalConnector(WorldEvent cause, WorldEvent effect, NarrativeContext context)
    {
        var symbols = new Dictionary<string, string>
        {
            ["cause_type"] = cause.EventType,
            ["effect_type"] = effect.EventType,
            ["cause_layer"] = cause.DomainLayer,
            ["effect_layer"] = effect.DomainLayer,
        };

        var result = _engine.ExpandRule("narrative/generic", "connector_because", context.Seed, symbols);
        return result.IsSuccess ? result.Text : " This led to ";
    }

    private static int GetLayerOrder(string domainLayer)
    {
        return domainLayer.ToUpperInvariant() switch
        {
            "GEOLOGY" => 0,
            "CLIMATE" => 1,
            "HYDROLOGY" => 2,
            "SPECIES" => 3,
            "LANGUAGE" => 4,
            "CULTURE" => 5,
            "POLITICAL" => 6,
            "HISTORY" => 7,
            _ => 99,
        };
    }
}
