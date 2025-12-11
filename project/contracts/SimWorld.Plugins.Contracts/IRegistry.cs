using System.Collections.Generic;

namespace SimWorld.Plugins.Contracts;

public interface IRegistry
{
    T Get<T>();

    T Get<T>(SelectionMode mode);

    IEnumerable<T> GetAll<T>();
}
