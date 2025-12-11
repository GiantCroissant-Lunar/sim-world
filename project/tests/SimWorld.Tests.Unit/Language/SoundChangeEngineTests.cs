using System;
using System.Collections.Generic;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Core.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public sealed class SoundChangeEngineTests
{
    private static SoundChangeRule CreateRule(
        string pattern,
        string replacement,
        string? before = null,
        string? after = null,
        double probability = 1.0)
    {
        return new SoundChangeRule
        {
            Id = "rule_test",
            Name = "Test Rule",
            Pattern = pattern,
            Replacement = replacement,
            EnvironmentBefore = before,
            EnvironmentAfter = after,
            Probability = probability
        };
    }

    [Fact]
    public void ApplyRule_Replaces_All_Matches_When_Probability_1()
    {
        var engine = new SoundChangeEngine(new Random(42));
        var rule = CreateRule("k", "g");

        var result = engine.ApplyRule("kaka", rule);

        Assert.Equal("gaga", result);
    }

    [Fact]
    public void RuleMatches_Respects_Environment_Before_And_After()
    {
        var engine = new SoundChangeEngine(new Random(42));
        // k → g / V _ [ie]
        var rule = CreateRule("k", "g", "V", "[ie]");

        Assert.True(engine.RuleMatches("aki", rule));   // a k i
        Assert.False(engine.RuleMatches("aka", rule));  // a k a (no front vowel after)
    }

    [Fact]
    public void GetMatchPositions_Returns_Zero_Based_Indices()
    {
        var engine = new SoundChangeEngine(new Random(42));
        var rule = CreateRule("k", "g");

        var positions = engine.GetMatchPositions("k_k_k", rule);

        Assert.Equal(new[] { 0, 2, 4 }, positions);
    }

    [Fact]
    public void ApplyRuleSet_Applies_Rules_In_Order()
    {
        var engine = new SoundChangeEngine(new Random(42));
        var r1 = CreateRule("k", "g");
        var r2 = CreateRule("g", "x");

        var result = engine.ApplyRuleSet("kaka", new List<SoundChangeRule> { r1, r2 });

        // k -> g -> x
        Assert.Equal("xaxa", result);
    }

    [Fact]
    public void ApplyRule_Honors_Zero_Probability()
    {
        var engine = new SoundChangeEngine(new Random(42));
        var rule = CreateRule("k", "g", probability: 0.0);

        var result = engine.ApplyRule("kaka", rule);

        Assert.Equal("kaka", result);
    }

    [Fact]
    public void ApplyRule_Uses_Probability_Per_Match()
    {
        // Use a deterministic random sequence so that some but not all matches
        // are transformed in a predictable way.
        var random = new SequencedRandom(0.1, 0.9, 0.1, 0.9); // apply, skip, apply, skip
        var engine = new SoundChangeEngine(random);
        var rule = CreateRule("k", "g", probability: 0.5);

        var result = engine.ApplyRule("kkkk", rule);

        // With the chosen sequence, the first and third matches apply.
        Assert.Equal("gkgk", result);
    }

    private sealed class SequencedRandom : Random
    {
        private readonly double[] _values;
        private int _index;

        public SequencedRandom(params double[] values)
        {
            _values = values ?? throw new ArgumentNullException(nameof(values));
            if (_values.Length == 0)
            {
                throw new ArgumentException("At least one value is required.", nameof(values));
            }
        }

        public override double NextDouble()
        {
            var value = _values[_index % _values.Length];
            _index++;
            return value;
        }
    }
}
