using Plate.SCG.DI.ConstructorInjection.Attributes;
using SimWorld.Host.Abstractions;

namespace SimWorld.Window.Avalonia.ViewModels;

[ConstructorInjection]
public partial class TimelineViewModel : ViewModelBase
{
    [ResolveInConstructor] private readonly IWorldStateReader _worldReader;
}
