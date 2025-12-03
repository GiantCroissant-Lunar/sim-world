using System;
using Arch.Core;
using Arch.Core.Extensions;
using SimWorld.Ecs;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class SimulationWorldTests
{
    public record struct Position(float X, float Y);
    public record struct Velocity(float Dx, float Dy);

    [Fact]
    public void Create_entity_and_move_via_query()
    {
        using var world = SimulationWorld.Create();

        var entity = world.CreateEntity(new Position(0, 0), new Velocity(1, 1));

        var query = world.CreateQuery<Position, Velocity>();

        world.Query(in query, (Entity e, ref Position pos, ref Velocity vel) =>
        {
            pos.X += vel.Dx;
            pos.Y += vel.Dy;
        });

        Position final = default;

        world.Query(in query, (Entity e, ref Position pos, ref Velocity vel) =>
        {
            if (e == entity)
            {
                final = pos;
            }
        });

        Assert.Equal(1, final.X);
        Assert.Equal(1, final.Y);
    }

    [Fact]
    public void Disposed_world_throws_on_use()
    {
        var world = SimulationWorld.Create();
        world.Dispose();

        Assert.Throws<ObjectDisposedException>(() =>
            world.CreateEntity(new Position(0, 0)));
    }
}
