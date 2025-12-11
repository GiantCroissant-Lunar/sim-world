using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Plate.SCG.DI.ConstructorInjection.Attributes;
using SimWorld.Host.Abstractions;
using SimWorld.Host.Abstractions.Models;

namespace SimWorld.Window.Avalonia.ViewModels;

[ConstructorInjection]
public partial class WorldMapViewModel : ViewModelBase
{
    [ResolveInConstructor] private readonly IWorldStateReader _worldReader;

    /// <summary>
    /// Regions for the current world and tick, used by the map view.
    /// </summary>
    public ObservableCollection<RegionView> Regions { get; } = new();

    // Manual constructor until source generators are fixed
    public WorldMapViewModel(IWorldStateReader worldReader)
    {
        _worldReader = worldReader ?? throw new ArgumentNullException(nameof(worldReader));
        _ = LoadInitialWorldAsync(CancellationToken.None);
    }

    private async Task LoadInitialWorldAsync(CancellationToken cancellationToken)
    {
        const string worldId = "world_demo_001";
        const long tick = 1000;

        try
        {
            var regions = await _worldReader.GetRegionsAsync(worldId, tick, cancellationToken)
                .ConfigureAwait(false);

            // Dispatch to UI thread for ObservableCollection modification
            await global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                Regions.Clear();
                foreach (var region in regions)
                {
                    Regions.Add(region);
                }
            });
        }
        catch
        {
            // For the dev inspector it's acceptable to silently fail;
            // an empty map simply means no world data is available yet.
        }
    }
}
