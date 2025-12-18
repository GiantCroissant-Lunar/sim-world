using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SimWorld.Ecs.Components;

public struct SoundChangeStateComponent : IEquatable<SoundChangeStateComponent>
{
    public Collection<string> AppliedRuleIds { get; set; }
    public Collection<string> PendingRuleIds { get; set; }

    public override bool Equals(object? obj)
        => obj is SoundChangeStateComponent other && Equals(other);

    public bool Equals(SoundChangeStateComponent other)
        => EqualityComparer<Collection<string>>.Default.Equals(AppliedRuleIds, other.AppliedRuleIds)
           && EqualityComparer<Collection<string>>.Default.Equals(PendingRuleIds, other.PendingRuleIds);

    public override int GetHashCode()
        => HashCode.Combine(AppliedRuleIds, PendingRuleIds);

    public static bool operator ==(SoundChangeStateComponent left, SoundChangeStateComponent right)
        => left.Equals(right);

    public static bool operator !=(SoundChangeStateComponent left, SoundChangeStateComponent right)
        => !left.Equals(right);
}
