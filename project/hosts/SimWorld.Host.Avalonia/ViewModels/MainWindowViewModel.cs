using System;
using System.Reactive.Linq;
using MessagePipe;
using Plate.SCG.DI.ConstructorInjection.Attributes;
using Plate.SCG.General.DisposePattern.Attributes;
using SimWorld.Host.Abstractions;

namespace SimWorld.Window.Avalonia.ViewModels;

[ConstructorInjection]
[DisposePattern]
public partial class MainWindowViewModel : ViewModelBase, IDisposable
{
    [ResolveInConstructor] private readonly IWorldStateReader _reader;
    [ResolveInConstructor] private readonly IPublisher<UiEvent> _eventPublisher;
    [ResolveInConstructor] private readonly WorldMapViewModel _worldMap;
    [ResolveInConstructor] private readonly TimelineViewModel _timeline;
    [ResolveInConstructor] private readonly EntityInspectorViewModel _entityInspector;
    [ResolveInConstructor, ToBeDisposed] private readonly EventListViewModel _eventList;

    [ToBeDisposed] private IDisposable? _tickSubscription;

    public WorldMapViewModel WorldMap => _worldMap;
    public TimelineViewModel Timeline => _timeline;
    public EntityInspectorViewModel EntityInspector => _entityInspector;
    public EventListViewModel EventList => _eventList;

    // Manual constructor until source generators are fixed
    public MainWindowViewModel(
        IWorldStateReader reader,
        IPublisher<UiEvent> eventPublisher,
        WorldMapViewModel worldMap,
        TimelineViewModel timeline,
        EntityInspectorViewModel entityInspector,
        EventListViewModel eventList)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _eventPublisher = eventPublisher ?? throw new ArgumentNullException(nameof(eventPublisher));
        _worldMap = worldMap ?? throw new ArgumentNullException(nameof(worldMap));
        _timeline = timeline ?? throw new ArgumentNullException(nameof(timeline));
        _entityInspector = entityInspector ?? throw new ArgumentNullException(nameof(entityInspector));
        _eventList = eventList ?? throw new ArgumentNullException(nameof(eventList));
        ConstructorEnd();
    }

    private void ConstructorEnd()
    {
        // Example reactive stream: emit a tick every second and publish to the event list
        _tickSubscription = Observable.Interval(TimeSpan.FromSeconds(1))
            .Subscribe(t => _eventPublisher.Publish(new UiEvent((long)t, "Tick", $"Tick {t}")));
    }

    // Manual dispose until source generators are fixed
    public void Dispose()
    {
        _tickSubscription?.Dispose();
        (_eventList as IDisposable)?.Dispose();
        GC.SuppressFinalize(this);
    }
}
