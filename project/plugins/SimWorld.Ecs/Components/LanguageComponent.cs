using System;

namespace SimWorld.Ecs.Components;

public struct LanguageComponent : IEquatable<LanguageComponent>
{
    public string LanguageId { get; set; }
    public string CurrentEra { get; set; }
    public long LastEvolutionTick { get; set; }

    public override bool Equals(object? obj)
        => obj is LanguageComponent other && Equals(other);

    public bool Equals(LanguageComponent other)
        => string.Equals(LanguageId, other.LanguageId, StringComparison.Ordinal)
           && string.Equals(CurrentEra, other.CurrentEra, StringComparison.Ordinal)
           && LastEvolutionTick == other.LastEvolutionTick;

    public override int GetHashCode()
        => HashCode.Combine(LanguageId, CurrentEra, LastEvolutionTick);

    public static bool operator ==(LanguageComponent left, LanguageComponent right)
        => left.Equals(right);

    public static bool operator !=(LanguageComponent left, LanguageComponent right)
        => !left.Equals(right);
}
