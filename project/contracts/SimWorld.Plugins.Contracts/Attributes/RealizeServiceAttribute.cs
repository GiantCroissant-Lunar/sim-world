using System;

namespace SimWorld.Plugins.Contracts.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class RealizeServiceAttribute : Attribute
{
    public Type ServiceType { get; }

    public RealizeServiceAttribute(Type serviceType)
    {
        ServiceType = serviceType ?? throw new ArgumentNullException(nameof(serviceType));
    }
}
