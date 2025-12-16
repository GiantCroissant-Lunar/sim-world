using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Abstractions.Ecs;

public sealed record WorldTickScalePolicy
{
    public required IReadOnlyDictionary<string, TickScale> Scales { get; init; }
}
