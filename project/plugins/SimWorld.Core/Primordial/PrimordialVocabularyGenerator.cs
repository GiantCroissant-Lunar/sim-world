using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SimWorld.Language.Primordial;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Core.Primordial;

/// <summary>
/// Generates Primordial vocabulary for world genesis.
/// </summary>
public static class PrimordialVocabularyGenerator
{
    private static readonly Dictionary<SemanticField, List<string>> CoreConcepts = new()
    {
        [SemanticField.Water] = new()
        {
            "flowing water", "still water", "deep water", "shallow water",
            "rain", "mist", "fog", "dew", "stream", "river", "lake", "sea", "ocean"
        },
        [SemanticField.Earth] = new()
        {
            "solid ground", "soft earth", "hard stone", "mountain", "hill", "valley",
            "plain", "desert", "forest", "soil", "rock", "cliff", "cave"
        },
        [SemanticField.Sky] = new()
        {
            "bright sky", "dark sky", "sun", "moon", "star", "cloud", "wind",
            "storm", "lightning", "thunder", "rainbow", "dawn", "dusk", "night"
        },
        [SemanticField.Fire] = new()
        {
            "small flame", "large fire", "hot ember", "smoke", "ash", "spark",
            "volcanic fire", "cooking fire", "warmth", "light", "destruction", "purification"
        },
        [SemanticField.Life] = new()
        {
            "living being", "growth", "birth", "death", "aging", "healing",
            "plant", "animal", "person", "spirit", "soul", "blood", "breath"
        },
        [SemanticField.Time] = new()
        {
            "moment", "duration", "past", "present", "future", "beginning", "end",
            "cycle", "season", "day", "night", "year", "eternity", "change"
        },
        [SemanticField.Motion] = new()
        {
            "slow movement", "fast movement", "upward", "downward", "forward", "backward",
            "circular", "straight", "jump", "fall", "rise", "flow", "stop"
        },
        [SemanticField.Quantity] = new()
        {
            "one", "many", "few", "much", "none", "all", "part", "whole",
            "large", "small", "more", "less", "equal", "enough", "too much"
        },
        [SemanticField.Quality] = new()
        {
            "good", "bad", "beautiful", "ugly", "strong", "weak", "hot", "cold",
            "bright", "dark", "loud", "quiet", "sharp", "dull", "smooth", "rough"
        },
        [SemanticField.Relation] = new()
        {
            "mother", "father", "child", "friend", "enemy", "lover", "ruler",
            "servant", "teacher", "student", "leader", "follower", "ally", "stranger"
        },
        [SemanticField.Action] = new()
        {
            "to give", "to take", "to make", "to destroy", "to see", "to hear",
            "to speak", "to eat", "to drink", "to sleep", "to wake", "to fight", "to love"
        },
        [SemanticField.Place] = new()
        {
            "home", "forest", "mountain", "valley", "river", "lake", "sea",
            "sky", "underground", "far", "near", "inside", "outside", "above", "below"
        },
        [SemanticField.Tool] = new()
        {
            "cutting tool", "hammer", "container", "weapon", "clothing", "shelter",
            "boat", "bridge", "path", "fire", "light", "rope", "net", "bag"
        }
    };

    private static readonly Random GlobalRandom = new Random(12345); // Fixed seed for determinism

    /// <summary>
    /// Generates a complete Primordial vocabulary.
    /// </summary>
    /// <param name="seed">Random seed for generation.</param>
    /// <param name="size">Target vocabulary size (default: 500).</param>
    /// <returns>Generated Primordial lexemes.</returns>
    public static async Task<IReadOnlyList<PrimordialLexeme>> GenerateVocabularyAsync(
        int seed = 12345,
        int size = 500)
    {
        var random = new Random(seed);
        var lexemes = new List<PrimordialLexeme>();
        var genesisTick = CanonicalTick.Genesis;

        // Generate core vocabulary (balanced across the curated semantic fields
        // that have explicit CoreConcepts configured).
        var coreCount = (int)(size * 0.8); // 80% core vocabulary
        var fields = CoreConcepts.Keys.ToArray();
        var conceptsPerField = coreCount / fields.Length;

        foreach (var field in fields)
        {
            var fieldConcepts = CoreConcepts[field];
            var fieldLexemes = GenerateFieldLexemes(field, fieldConcepts, conceptsPerField, random, genesisTick);
            lexemes.AddRange(fieldLexemes);
        }

        // Generate compound words (20% of vocabulary)
        var compoundCount = size - lexemes.Count;
        var compounds = GenerateCompounds(lexemes, compoundCount, random, genesisTick.Add(1));
        lexemes.AddRange(compounds);

        // Ensure we have the target size
        while (lexemes.Count < size)
        {
            var randomField = (SemanticField)random.Next(Enum.GetValues<SemanticField>().Length);
            var extraLexeme = GenerateSingleLexeme(randomField, $"concept_{lexemes.Count}", random, genesisTick);
            lexemes.Add(extraLexeme);
        }

        // Trim if we have too many
        if (lexemes.Count > size)
        {
            lexemes = lexemes.Take(size).ToList();
        }

        return await Task.FromResult(lexemes.AsReadOnly());
    }

    /// <summary>
    /// Generates lexemes for a specific semantic field.
    /// </summary>
    private static List<PrimordialLexeme> GenerateFieldLexemes(
        SemanticField field,
        List<string> concepts,
        int count,
        Random random,
        CanonicalTick createdTick)
    {
        var lexemes = new List<PrimordialLexeme>();
        var availableConcepts = concepts.ToList();

        for (int i = 0; i < count && availableConcepts.Count > 0; i++)
        {
            var conceptIndex = random.Next(availableConcepts.Count);
            var concept = availableConcepts[conceptIndex];
            availableConcepts.RemoveAt(conceptIndex);

            var lexeme = GenerateSingleLexeme(field, concept, random, createdTick);
            lexemes.Add(lexeme);
        }

        return lexemes;
    }

    /// <summary>
    /// Generates a single Primordial lexeme.
    /// </summary>
    private static PrimordialLexeme GenerateSingleLexeme(
        SemanticField field,
        string meaning,
        Random random,
        CanonicalTick createdTick)
    {
        var trueForm = GenerateTrueForm(field, random);
        var id = $"prim_{field.ToString().ToLower()}_{random.Next(1000):D3}";

        return new PrimordialLexeme
        {
            Id = id,
            TrueForm = trueForm,
            Meaning = meaning,
            Field = field,
            CreatedTick = createdTick.Value,
            CompoundOf = null // Root lexeme
        };
    }

    /// <summary>
    /// Generates a true phonological form for a lexeme.
    /// </summary>
    private static string GenerateTrueForm(SemanticField field, Random random)
    {
        var phonology = PrimordialPhonology.DeriveSubset(0.7f, random); // Medium complexity
        var syllableCount = random.Next(1, 4); // 1-3 syllables
        var syllables = new List<string>();

        for (int i = 0; i < syllableCount; i++)
        {
            syllables.Add(GenerateSyllable(phonology, random));
        }

        var word = string.Join("", syllables);

        // Add diacritics for long vowels (20% chance)
        if (random.NextDouble() < 0.2)
        {
            word = AddLongVowelDiacritics(word, random);
        }

        // Capitalize first letter for proper nouns (mountains, rivers, etc.)
        if (field == SemanticField.Place || field == SemanticField.Water)
        {
            if (word.Length > 0)
                word = char.ToUpper(word[0]) + word.Substring(1);
        }

        return word;
    }

    /// <summary>
    /// Generates a single syllable using a derived phoneme inventory.
    /// </summary>
    private static string GenerateSyllable(PhonemeInventory phonology, Random random)
    {
        var structure = (float)random.NextDouble() switch
        {
            < 0.4f => "CV", // Consonant-Vowel (most common)
            < 0.7f => "CVC", // Consonant-Vowel-Consonant
            < 0.85f => "VC", // Vowel-Consonant
            < 0.95f => "V", // Vowel only
            _ => "CCV" // Complex onset
        };

        var syllable = "";

        foreach (var charType in structure)
        {
            switch (charType)
            {
                case 'C':
                    var consonants = phonology.Consonants.ToList();
                    syllable += consonants[random.Next(consonants.Count)];
                    break;
                case 'V':
                    var vowels = phonology.Vowels.Concat(phonology.Diphthongs).ToList();
                    syllable += vowels[random.Next(vowels.Count)];
                    break;
            }
        }

        return syllable;
    }

    /// <summary>
    /// Adds diacritics to mark long vowels.
    /// </summary>
    private static string AddLongVowelDiacritics(string word, Random random)
    {
        var vowels = new[] { 'a', 'e', 'i', 'o', 'u' };
        var diacritics = new[] { 'â', 'ê', 'î', 'ô', 'û' };

        var result = word.ToCharArray();
        var vowelIndices = new List<int>();

        for (int i = 0; i < result.Length; i++)
        {
            if (vowels.Contains(result[i]))
                vowelIndices.Add(i);
        }

        if (vowelIndices.Count > 0)
        {
            var longVowelIndex = vowelIndices[random.Next(vowelIndices.Count)];
            var vowelIndex = Array.IndexOf(vowels, result[longVowelIndex]);
            result[longVowelIndex] = diacritics[vowelIndex];
        }

        return new string(result);
    }

    /// <summary>
    /// Generates compound lexemes from existing root lexemes.
    /// </summary>
    private static List<PrimordialLexeme> GenerateCompounds(
        List<PrimordialLexeme> roots,
        int count,
        Random random,
        CanonicalTick createdTick)
    {
        var compounds = new List<PrimordialLexeme>();
        var availableRoots = roots.Where(r => r.CompoundOf == null).ToList();

        for (int i = 0; i < count && availableRoots.Count >= 2; i++)
        {
            // Select two random roots
            var root1Index = random.Next(availableRoots.Count);
            var root1 = availableRoots[root1Index];
            availableRoots.RemoveAt(root1Index);

            var root2Index = random.Next(availableRoots.Count);
            var root2 = availableRoots[root2Index];
            availableRoots.RemoveAt(root2Index);

            // Create compound (deterministic by reusing the provided RNG)
            var compoundForm = CombineForms(root1.TrueForm, root2.TrueForm, random);
            var compoundMeaning = $"{root1.Meaning} + {root2.Meaning}";
            var compoundField = root1.Field; // Primary field

            var compound = new PrimordialLexeme
            {
                Id = $"prim_compound_{i:D3}",
                TrueForm = compoundForm,
                Meaning = compoundMeaning,
                Field = compoundField,
                CreatedTick = createdTick.Value,
                CompoundOf = new List<string> { root1.Id, root2.Id }
            };

            compounds.Add(compound);
        }

        return compounds;
    }

    /// <summary>
    /// Combines two Primordial forms into a compound.
    /// </summary>
    private static string CombineForms(string form1, string form2, Random random)
    {
        // Simple concatenation with potential linking sound
        var linker = "";

        // Add linking consonant if both forms end and start with vowels
        if (IsVowel(form1.LastOrDefault()) && IsVowel(form2.FirstOrDefault()))
        {
            var linkingConsonants = new[] { 'r', 'l', 'n', 'm', 's' };
            linker = linkingConsonants[random.Next(linkingConsonants.Length)].ToString();
        }

        return form1 + linker + form2;
    }

    /// <summary>
    /// Checks if a character is a vowel.
    /// </summary>
    private static bool IsVowel(char c)
    {
        return "aeiouâêîôû".Contains(c);
    }

    /// <summary>
    /// Validates generated vocabulary completeness.
    /// </summary>
    /// <param name="lexemes">Generated lexemes.</param>
    /// <returns>Validation result with any issues.</returns>
    public static VocabularyValidation ValidateVocabulary(IReadOnlyList<PrimordialLexeme> lexemes)
    {
        var issues = new List<string>();
        var fieldCounts = lexemes.GroupBy(l => l.Field).ToDictionary(g => g.Key, g => g.Count());

        // Check minimum coverage per field
        var minimumPerField = lexemes.Count / Enum.GetValues<SemanticField>().Length;
        foreach (var field in Enum.GetValues<SemanticField>())
        {
            if (!fieldCounts.ContainsKey(field))
            {
                issues.Add($"Missing lexemes for semantic field: {field}");
            }
            else if (fieldCounts[field] < minimumPerField / 2)
            {
                issues.Add($"Insufficient lexemes for {field}: {fieldCounts[field]} (minimum: {minimumPerField / 2})");
            }
        }

        // Check for duplicate forms
        var duplicateForms = lexemes
            .GroupBy(l => l.TrueForm.ToLowerInvariant())
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicateForms.Count > 0)
        {
            issues.Add($"Duplicate true forms found: {string.Join(", ", duplicateForms)}");
        }

        // Check compound integrity
        var invalidCompounds = lexemes
            .Where(l => l.CompoundOf != null)
            .Where(l => !l.CompoundOf.All(id => lexemes.Any(root => root.Id == id)))
            .ToList();

        if (invalidCompounds.Count > 0)
        {
            issues.Add($"Compounds with missing components: {invalidCompounds.Count}");
        }

        return new VocabularyValidation
        {
            IsValid = issues.Count == 0,
            Issues = issues,
            FieldCounts = fieldCounts,
            TotalLexemes = lexemes.Count,
            CompoundCount = lexemes.Count(l => l.CompoundOf != null),
            RootCount = lexemes.Count(l => l.CompoundOf == null)
        };
    }
}

/// <summary>
/// Result of vocabulary validation.
/// </summary>
public record VocabularyValidation
{
    public bool IsValid { get; init; }
    public IReadOnlyList<string> Issues { get; init; } = Array.Empty<string>();
    public Dictionary<SemanticField, int> FieldCounts { get; init; } = new();
    public int TotalLexemes { get; init; }
    public int CompoundCount { get; init; }
    public int RootCount { get; init; }
}
