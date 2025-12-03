using System;
using SimWorld.Abstractions.Primordial;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public class PrimordialPhonologyTests
{
    [Fact]
    public void DeriveSubset_Throws_WhenComplexityOutOfRange()
    {
        var rng = new Random(123);

        Assert.Throws<ArgumentOutOfRangeException>(() => PrimordialPhonology.DeriveSubset(-0.1f, rng));
        Assert.Throws<ArgumentOutOfRangeException>(() => PrimordialPhonology.DeriveSubset(1.1f, rng));
    }

    [Theory]
    [InlineData(0.2f)]
    [InlineData(0.5f)]
    [InlineData(1.0f)]
    public void DeriveSubset_RespectsComplexityAndMinimumInventory(float complexity)
    {
        var rng = new Random(42);

        var inventory = PrimordialPhonology.DeriveSubset(complexity, rng);

        Assert.NotNull(inventory);
        Assert.NotEmpty(inventory.Consonants);
        Assert.NotEmpty(inventory.Vowels);

        // Minimum viability checks
        Assert.True(inventory.Consonants.Length >= 5, "Should retain at least 5 consonants.");
        Assert.True(inventory.Vowels.Length >= 3, "Should retain at least 3 vowels.");

        // Higher complexity should not result in fewer phonemes than lower complexity
        if (Math.Abs(complexity - 1.0f) < 0.0001f)
        {
            Assert.Equal(PrimordialPhonology.Consonants.Length, inventory.Consonants.Length);
            Assert.Equal(PrimordialPhonology.Vowels.Length, inventory.Vowels.Length);
        }
    }

    [Fact]
    public void DeriveSubset_IsDeterministic_ForSameSeedAndComplexity()
    {
        var rng1 = new Random(99);
        var rng2 = new Random(99);

        var inv1 = PrimordialPhonology.DeriveSubset(0.7f, rng1);
        var inv2 = PrimordialPhonology.DeriveSubset(0.7f, rng2);

        Assert.Equal(inv1.Consonants, inv2.Consonants);
        Assert.Equal(inv1.Vowels, inv2.Vowels);
        Assert.Equal(inv1.Diphthongs, inv2.Diphthongs);
    }
}
