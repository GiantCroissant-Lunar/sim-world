using System;
using System.Linq;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;
using SimWorld.Core.Primordial;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public class PrimordialVocabularyGeneratorTests
{
    [Fact]
    public async Task GenerateVocabularyAsync_ProducesRequestedSize_AndIsDeterministic()
    {
        const int size = 200;
        const int seed = 1234;

        var vocab1 = await PrimordialVocabularyGenerator.GenerateVocabularyAsync(seed, size);
        var vocab2 = await PrimordialVocabularyGenerator.GenerateVocabularyAsync(seed, size);

        Assert.Equal(size, vocab1.Count);
        Assert.Equal(size, vocab2.Count);

        // Determinism: same seed and size -> identical sequence of Ids and TrueForms
        for (var i = 0; i < size; i++)
        {
            Assert.Equal(vocab1[i].Id, vocab2[i].Id);
            Assert.Equal(vocab1[i].TrueForm, vocab2[i].TrueForm);
            Assert.Equal(vocab1[i].Field, vocab2[i].Field);
        }
    }

    [Fact]
    public async Task GenerateVocabularyAsync_ProvidesCoverageAcrossSemanticFields()
    {
        const int size = 500;
        var vocab = await PrimordialVocabularyGenerator.GenerateVocabularyAsync(size: size);

        var validation = PrimordialVocabularyGenerator.ValidateVocabulary(vocab);

        Assert.True(validation.TotalLexemes >= size);
        Assert.True(validation.FieldCounts.Count > 0);
        Assert.True(validation.RootCount > 0);
        Assert.True(validation.CompoundCount > 0);
    }

    [Fact]
    public void ValidateVocabulary_DetectsMissingFieldCoverage()
    {
        var singleFieldLexemes = new[]
        {
            new PrimordialLexeme
            {
                Id = "prim_test_001",
                TrueForm = "lin",
                Meaning = "test",
                Field = SemanticField.Water,
                CreatedTick = 0,
                CompoundOf = null
            }
        };

        var validation = PrimordialVocabularyGenerator.ValidateVocabulary(singleFieldLexemes);

        Assert.False(validation.IsValid);
        Assert.Contains(validation.Issues, issue => issue.Contains("Missing lexemes for semantic field", StringComparison.Ordinal));
    }
}
