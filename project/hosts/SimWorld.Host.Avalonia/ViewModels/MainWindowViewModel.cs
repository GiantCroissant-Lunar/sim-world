using CommunityToolkit.Mvvm.ComponentModel;
using SimWorld.Host.Abstractions;

namespace SimWorld.Host.Avalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IWorldStateReader _reader;

    public WorldMapViewModel WorldMap { get; }
    public TimelineViewModel Timeline { get; }
    public EntityInspectorViewModel EntityInspector { get; }
    public EventListViewModel EventList { get; }

    public MainWindowViewModel(IWorldStateReader reader)
    {
        _reader = reader;

        // Initialize sub-view models
        // In a real app, these might be injected or created via factories
        WorldMap = new WorldMapViewModel();
        Timeline = new TimelineViewModel();
        EntityInspector = new EntityInspectorViewModel();
        EventList = new EventListViewModel();
    }
}
