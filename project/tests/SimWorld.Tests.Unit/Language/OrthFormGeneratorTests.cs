using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Core.Services;
using Xunit;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Tests.Unit.Language;

public sealed class OrthFormGeneratorTests
{
    private sealed class StubSoundChangeEngine : ISoundChangeEngine
    {
        private readonly string _result;

        public StubSoundChangeEngine(string result)
        {
            _result = result;
        }

        public bool WasCalled { get; private set; }
        public string? LastInput { get; private set; }
        public IReadOnlyList<SoundChangeRule>? LastRules { get; private set; }

        public string ApplyRule(string input, SoundChangeRule rule)
        {
            throw new NotImplementedException();
        }

        public string ApplyRuleSet(string input, IReadOnlyList<SoundChangeRule> rules)
        {
            WasCalled = true;
            LastInput = input;
            LastRules = rules;
            return _result;
        }

        public bool RuleMatches(string input, SoundChangeRule rule)
        {
            throw new NotImplementedException();
        }

        public IReadOnlyList<int> GetMatchPositions(string input, SoundChangeRule rule)
        {
            throw new NotImplementedException();
        }
    }

    private static Lexeme CreateLexeme(string id, string gloss, string abstractPhonology)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = "lang_test",
            Gloss = gloss,
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = abstractPhonology,
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    private static SoundChangeRule CreateRule(string id)
    {
        return new SoundChangeRule
        {
            Id = id,
            Name = id,
            Pattern = "x",
            Replacement = "y",
            EnvironmentBefore = null,
            EnvironmentAfter = null,
            Probability = 1.0
        };
    }

    [Fact]
    public void Generate_Uses_SoundChangeEngine_When_Rules_Present()
    {
        var engine = new StubSoundChangeEngine("SURFACE");
        var generator = new OrthFormGenerator(engine);
        var lexeme = CreateLexeme("lex1", "river", "linvaar");
        var tick = AbstractionsCanonicalTick.FromLong(42);
        var rules = new List<SoundChangeRule>
        {
            CreateRule("rule_1"),
            CreateRule("rule_2")
        };

        var orth = generator.Generate(lexeme, "latin", tick, rules);

        Assert.True(engine.WasCalled);
        Assert.Equal("linvaar", engine.LastInput);
        Assert.Equal(2, engine.LastRules?.Count);
        Assert.Equal("SURFACE", orth.Surface);
        Assert.Equal("SURFACE", orth.Ipa);
        Assert.Equal(new[] { "rule_1", "rule_2" }, orth.DerivationChain);
        Assert.Equal("lex1", orth.LexemeId);
        Assert.Equal("latin", orth.ScriptId);
        Assert.Equal("orth_latin_lex1", orth.Id);
        Assert.Equal(42, orth.CreatedTick.Value);
        Assert.Equal("/SURFACE/", orth.NormalizedIpa);
    }

    [Fact]
    public void Generate_Skips_SoundChangeEngine_When_No_Rules()
    {
        var engine = new StubSoundChangeEngine("SHOULD_NOT_BE_USED");
        var generator = new OrthFormGenerator(engine);
        var lexeme = CreateLexeme("lex2", "river", "linvaar");
        var tick = AbstractionsCanonicalTick.FromLong(10);

        var orth = generator.Generate(lexeme, "latin", tick, Array.Empty<SoundChangeRule>());

        Assert.False(engine.WasCalled);
        Assert.Equal("linvaar", orth.Surface);
        Assert.Equal("linvaar", orth.Ipa);
        Assert.Empty(orth.DerivationChain);
    }

    [Fact]
    public void Generate_Falls_Back_To_Gloss_When_AbstractPhonology_Missing()
    {
        var engine = new StubSoundChangeEngine("IGNORED");
        var generator = new OrthFormGenerator(engine);
        var lexeme = CreateLexeme("lex3", "river", string.Empty);
        var tick = AbstractionsCanonicalTick.FromLong(5);

        var orth = generator.Generate(lexeme, "latin", tick, Array.Empty<SoundChangeRule>());

        Assert.Equal("river", orth.Surface);
        Assert.Equal("river", orth.Ipa);
    }
}
