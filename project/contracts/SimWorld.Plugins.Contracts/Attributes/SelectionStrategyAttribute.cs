using System;

namespace SimWorld.Plugins.Contracts.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class SelectionStrategyAttribute : Attribute
{
    public SimWorld.Plugins.Contracts.SelectionMode Mode { get; }

    public SelectionStrategyAttribute(SimWorld.Plugins.Contracts.SelectionMode mode)
    {
        Mode = mode;
    }
}
