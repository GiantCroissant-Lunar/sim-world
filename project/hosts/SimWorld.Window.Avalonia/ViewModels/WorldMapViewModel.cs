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

    private string _currentWorldId = string.Empty;
    private Action<string>? _logCallback;

    /// <summary>
    /// Regions for the current world and tick, used by the map view.
    /// </summary>
    public ObservableCollection<RegionView> Regions { get; } = new();

    /// <summary>
    /// Log callback for debugging (exposed for binding).
    /// </summary>
    public Action<string>? LogCallback => _logCallback;

    /// <summary>
    /// Currently loaded world ID.
    /// </summary>
    public string CurrentWorldId => _currentWorldId;

    // Manual constructor until source generators are fixed
    public WorldMapViewModel(IWorldStateReader worldReader)
    {
        _worldReader = worldReader ?? throw new ArgumentNullException(nameof(worldReader));
    }

    public void SetLogCallback(Action<string> logCallback)
    {
        _logCallback = logCallback;
    }

    /// <summary>
    /// Loads regions for the specified world.
    /// </summary>
    public async Task LoadWorldAsync(string worldId, long tick = 0, CancellationToken cancellationToken = default)
    {
        _currentWorldId = worldId;

        try
        {
            _logCallback?.Invoke($"LoadWorldAsync called with worldId={worldId}, tick={tick}");

            var regions = await _worldReader.GetRegionsAsync(worldId, tick, cancellationToken)
                .ConfigureAwait(false);

            _logCallback?.Invoke($"LoadWorldAsync: Found {regions.Count} regions for world {worldId} at tick {tick}");

            if (regions.Count > 0)
            {
                var firstRegion = regions[0];
                _logCallback?.Invoke($"First region: Id={firstRegion.RegionId}, Polygon points={firstRegion.Polygon.Count}");
            }
            else
            {
                _logCallback?.Invoke("WARNING: No regions found!");
            }

            // Dispatch to UI thread for ObservableCollection modification
            await global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                Regions.Clear();
                foreach (var region in regions)
                {
                    Regions.Add(region);
                }
                _logCallback?.Invoke($"Added {Regions.Count} regions to UI ObservableCollection");

            });
        }
        catch (Exception ex)
        {
            _logCallback?.Invoke($"LoadWorldAsync ERROR: {ex.Message}");
            // For the dev inspector it's acceptable to silently fail;
            // an empty map simply means no world data is available yet.
        }
    }
}
