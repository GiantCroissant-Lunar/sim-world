using System;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using MessagePipe;
using Plate.SCG.DI.ConstructorInjection.Attributes;
using Plate.SCG.General.DisposePattern.Attributes;

namespace SimWorld.Window.Avalonia.ViewModels;

[ConstructorInjection]
[DisposePattern]
public partial class EventListViewModel : ViewModelBase, IDisposable
{
    [ResolveInConstructor] private readonly ISubscriber<UiEvent> _subscriber;

    public ObservableCollection<UiEvent> Events { get; } = new();

    [ToBeDisposed] private IDisposable? _subscription;

    // Manual constructor until source generators are fixed
    public EventListViewModel(ISubscriber<UiEvent> subscriber)
    {
        _subscriber = subscriber ?? throw new ArgumentNullException(nameof(subscriber));
        ConstructorEnd();
    }

    private void ConstructorEnd()
    {
        _subscription = _subscriber.Subscribe(message =>
        {
            Dispatcher.UIThread.Post(() => Events.Add(message));
        });
    }

    // Manual dispose until source generators are fixed
    public void Dispose()
    {
        _subscription?.Dispose();
        GC.SuppressFinalize(this);
    }
}
