using SimWorld.Ecs.Components;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class ComponentTests
{
    [Fact]
    public void TickComponent_is_value_type_and_initializable()
    {
        var component = new TickComponent
        {
            CreatedAt = 10,
            UpdatedAt = 20
        };

        Assert.Equal(10, component.CreatedAt);
        Assert.Equal(20, component.UpdatedAt);
    }

    [Fact]
    public void IdComponent_is_value_type_and_holds_value()
    {
        var component = new IdComponent
        {
            Value = "entity_123"
        };

        Assert.Equal("entity_123", component.Value);
    }

    [Fact]
    public void Components_exhibit_value_copy_semantics()
    {
        var original = new TickComponent
        {
            CreatedAt = 1,
            UpdatedAt = 2
        };

        var copy = original;
        copy.UpdatedAt = 3;

        Assert.Equal(2, original.UpdatedAt);
        Assert.Equal(3, copy.UpdatedAt);
    }

    [Fact]
    public void IdComponent_equality_and_hashcode_are_value_based()
    {
        var a1 = new IdComponent { Value = "entity_123" };
        var a2 = new IdComponent { Value = "entity_123" };
        var b = new IdComponent { Value = "other" };
        var empty1 = new IdComponent();
        var empty2 = new IdComponent();

        Assert.True(a1.Equals(a2));
        Assert.True(a1.Equals((object)a2));
        Assert.False(a1.Equals(b));
        Assert.False(a1.Equals(new object()));

        Assert.Equal(a1.GetHashCode(), a2.GetHashCode());
        Assert.Equal(0, empty1.GetHashCode());
        Assert.Equal(empty1, empty2);
        Assert.True(a1 == a2);
        Assert.True(a1 != b);
    }

    [Fact]
    public void TickComponent_equality_and_hashcode_are_value_based()
    {
        var a1 = new TickComponent { CreatedAt = 1, UpdatedAt = 2 };
        var a2 = new TickComponent { CreatedAt = 1, UpdatedAt = 2 };
        var b = new TickComponent { CreatedAt = 1, UpdatedAt = 3 };

        Assert.True(a1.Equals(a2));
        Assert.True(a1.Equals((object)a2));
        Assert.False(a1.Equals(b));
        Assert.False(a1.Equals(new object()));

        Assert.Equal(a1.GetHashCode(), a2.GetHashCode());
        Assert.True(a1 == a2);
        Assert.True(a1 != b);
    }
}
