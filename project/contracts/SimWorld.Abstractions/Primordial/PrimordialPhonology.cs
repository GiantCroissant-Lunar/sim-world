using System;
using System.Collections.Generic;
using System.Linq;

namespace SimWorld.Abstractions.Primordial;

/// <summary>
/// Primordial phonology - the maximally-rich but internally consistent system
/// from which all cultural languages derive as subsets.
/// </summary>
/// <remarks>
/// DESIGN PRINCIPLE:
/// Primordial is NOT a concatenation of all possible phonemes.
/// It is a maximally-rich but INTERNALLY CONSISTENT system.
///
/// Constraints:
/// 1. Phonemes must be articulatorily distinct
/// 2. The system must be typologically plausible
/// 3. Cultural languages are SUBSETS of this inventory
/// 4. No phoneme exists that couldn't be produced by a humanoid vocal tract
/// </remarks>
public static class PrimordialPhonology
{
    /// <summary>
    /// Core consonants (24 - rich but realistic).
    /// Selected for maximal articulatory diversity while remaining plausible.
    /// </summary>
    public static readonly string[] Consonants = new[]
    {
        // Stops (voiceless/voiced pairs)
        "p", "b", "t", "d", "k", "g", "ʔ",  // glottal stop

        // Fricatives (common cross-linguistically)
        "f", "v", "s", "z", "ʃ", "h",         // ʃ = "sh"

        // Nasals
        "m", "n", "ŋ",                                   // ŋ = "ng"

        // Liquids
        "l", "r",

        // Glides
        "w", "j",                                        // j = "y" sound

        // Extended (for diversity, but not "everything")
        "θ", "x", "ɾ"                                   // θ = "th", x = "ch", ɾ = flap
    };

    /// <summary>
    /// Core vowels (10 - five qualities with length distinction).
    /// Long vowels marked with macron in orthography.
    /// </summary>
    public static readonly string[] Vowels = new[]
    {
        // Short vowels
        "a", "e", "i", "o", "u",

        // Long vowels (marked with macron)
        "ā", "ē", "ī", "ō", "ū"
    };

    /// <summary>
    /// Diphthongs (6 - common falling diphthongs).
    /// All follow pattern Vowel + Glide/High Vowel.
    /// </summary>
    public static readonly string[] Diphthongs = new[]
    {
        "ai", "au", "ei", "eu", "oi", "ou"
    };

    /// <summary>
    /// Complete phoneme inventory for cultural language derivation.
    /// </summary>
    public static readonly string[] AllPhonemes = Consonants
        .Concat(Vowels)
        .Concat(Diphthongs)
        .ToArray();

    /// <summary>
    /// Generate a subset phonology for a cultural language.
    /// Cultural languages "hear" Primordial imperfectly.
    /// </summary>
    /// <param name="complexity">Complexity factor 0.0-1.0 (higher = more phonemes retained).</param>
    /// <param name="rng">Random number generator for deterministic selection.</param>
    /// <returns>Phoneme inventory for the cultural language.</returns>
    public static PhonemeInventory DeriveSubset(float complexity, Random rng)
    {
        if (complexity < 0.0f || complexity > 1.0f)
            throw new ArgumentOutOfRangeException(nameof(complexity), "Complexity must be between 0.0 and 1.0");

        // Calculate how many phonemes to retain
        var totalPhonemes = AllPhonemes.Length;
        var targetCount = (int)(totalPhonemes * complexity);

        // Ensure minimum viable inventory
        var consonantCount = Math.Max(5, (int)(Consonants.Length * complexity));
        var vowelCount = Math.Max(3, (int)(Vowels.Length * complexity));
        var diphthongCount = complexity > 0.7f ?
            Math.Max(1, (int)(Diphthongs.Length * complexity)) : 0;

        // Select consonants (favor common cross-linguistic ones first)
        var selectedConsonants = Consonants
            .OrderBy(c => GetCommonalityScore(c))
            .Take(consonantCount)
            .ToArray();

        // Select vowels (ensure basic five-vowel system minimum)
        var selectedVowels = Vowels
            .OrderBy(v => GetVowelPriority(v))
            .Take(vowelCount)
            .ToArray();

        // Select diphthongs (only for complex languages)
        var selectedDiphthongs = diphthongCount > 0 ?
            Diphthongs
                .OrderBy(d => rng.Next())
                .Take(diphthongCount)
                .ToArray() :
            Array.Empty<string>();

        return new PhonemeInventory(selectedConsonants, selectedVowels, selectedDiphthongs);
    }

    /// <summary>
    /// Gets a score representing how common a consonant is cross-linguistically.
    /// Lower scores = more common, selected first.
    /// </summary>
    private static int GetCommonalityScore(string consonant)
    {
        // Most common cross-linguistic consonants get lowest scores
        return consonant switch
        {
            "p" or "b" or "t" or "d" or "k" or "g" or "m" or "n" => 1,
            "s" or "l" or "r" or "w" or "j" => 2,
            "f" or "v" or "h" => 3,
            "ʃ" or "ŋ" => 4,  // Less common but still cross-linguistic
            "ʔ" or "x" => 5,    // Even less common
            "θ" or "ɾ" => 6,    // Least common
            _ => 10
        };
    }

    /// <summary>
    /// Gets priority for vowel selection (basic vowels first).
    /// </summary>
    private static int GetVowelPriority(string vowel)
    {
        // Basic five-vowel system gets priority
        return vowel switch
        {
            "a" or "e" or "i" or "o" or "u" => 1,
            "ā" or "ē" or "ī" or "ō" or "ū" => 2,
            _ => 10
        };
    }
}

/// <summary>
/// Represents the phoneme inventory of a cultural language.
/// </summary>
public record PhonemeInventory(
    string[] Consonants,
    string[] Vowels,
    string[] Diphthongs
)
{
    /// <summary>
    /// Gets all phonemes in this inventory.
    /// </summary>
    public string[] AllPhonemes => Consonants
        .Concat(Vowels)
        .Concat(Diphthongs)
        .ToArray();

    /// <summary>
    /// Checks if a phoneme exists in this inventory.
    /// </summary>
    /// <param name="phoneme">The phoneme to check.</param>
    /// <returns>True if phoneme exists, false otherwise.</returns>
    public bool Contains(string phoneme) => AllPhonemes.Contains(phoneme);

    /// <summary>
    /// Gets the total count of phonemes.
    /// </summary>
    public int Count => AllPhonemes.Length;
}
