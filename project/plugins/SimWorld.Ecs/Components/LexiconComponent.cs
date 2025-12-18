using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SimWorld.Ecs.Components;

public struct LexiconComponent : IEquatable<LexiconComponent>
{
    public Collection<string> LexemeIds { get; set; }

    public override bool Equals(object? obj)
        => obj is LexiconComponent other && Equals(other);

    public bool Equals(LexiconComponent other)
        => EqualityComparer<Collection<string>>.Default.Equals(LexemeIds, other.LexemeIds);

    public override int GetHashCode()
        => HashCode.Combine(LexemeIds);

    public static bool operator ==(LexiconComponent left, LexiconComponent right)
        => left.Equals(right);

    public static bool operator !=(LexiconComponent left, LexiconComponent right)
        => !left.Equals(right);
}
