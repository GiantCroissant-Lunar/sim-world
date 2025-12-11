using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using SimWorld.Host.Abstractions.Models;

namespace SimWorld.Window.Avalonia.Controls;

/// <summary>
/// Simple control that renders region polygons for the dev inspector.
/// </summary>
public class RegionPolygonControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<RegionView>?> RegionsProperty =
        AvaloniaProperty.Register<RegionPolygonControl, IReadOnlyList<RegionView>?>(nameof(Regions));

    public static readonly StyledProperty<Action<string>?> LogCallbackProperty =
        AvaloniaProperty.Register<RegionPolygonControl, Action<string>?>(nameof(LogCallback));

    /// <summary>
    /// Regions to render.
    /// </summary>
    public IReadOnlyList<RegionView>? Regions
    {
        get => GetValue(RegionsProperty);
        set => SetValue(RegionsProperty, value);
    }

    /// <summary>
    /// Callback for logging debug messages.
    /// </summary>
    public Action<string>? LogCallback
    {
        get => GetValue(LogCallbackProperty);
        set => SetValue(LogCallbackProperty, value);
    }

    static RegionPolygonControl()
    {
        RegionsProperty.Changed.AddClassHandler<RegionPolygonControl>((control, e) => control.OnRegionsChanged(e));
    }

    private void OnRegionsChanged(AvaloniaPropertyChangedEventArgs e)
    {
        // Unsubscribe from old collection
        if (e.OldValue is System.Collections.Specialized.INotifyCollectionChanged oldCollection)
        {
            oldCollection.CollectionChanged -= OnRegionsCollectionChanged;
        }

        // Subscribe to new collection
        if (e.NewValue is System.Collections.Specialized.INotifyCollectionChanged newCollection)
        {
            newCollection.CollectionChanged += OnRegionsCollectionChanged;
        }

        InvalidateVisual();
    }

    private void OnRegionsCollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        LogCallback?.Invoke($"RegionPolygonControl: Collection changed, invalidating visual");
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var regions = Regions;
        if (regions is null || regions.Count == 0)
        {
            LogCallback?.Invoke("RegionPolygonControl.Render: No regions to render");
            return;
        }

        LogCallback?.Invoke($"RegionPolygonControl.Render: Rendering {regions.Count} regions");

        // Compute bounds from all region polygons
        var allPoints = regions.SelectMany(r => r.Polygon).ToList();
        if (allPoints.Count == 0)
        {
            LogCallback?.Invoke("RegionPolygonControl.Render: No points in polygons");
            return;
        }

        LogCallback?.Invoke($"RegionPolygonControl.Render: Total points: {allPoints.Count}");

        var minX = allPoints.Min(p => p.X);
        var maxX = allPoints.Max(p => p.X);
        var minY = allPoints.Min(p => p.Y);
        var maxY = allPoints.Max(p => p.Y);

        LogCallback?.Invoke($"RegionPolygonControl.Render: Bounds: ({minX:F2}, {minY:F2}) to ({maxX:F2}, {maxY:F2})");

        var width = Math.Max(1, maxX - minX);
        var height = Math.Max(1, maxY - minY);

        var bounds = Bounds;
        LogCallback?.Invoke($"RegionPolygonControl.Render: Control bounds: {bounds.Width:F2} x {bounds.Height:F2}");

        var scaleX = bounds.Width / width;
        var scaleY = bounds.Height / height;
        var scale = Math.Min(scaleX, scaleY);

        LogCallback?.Invoke($"RegionPolygonControl.Render: Scale: {scale:F6}");

        var offsetX = bounds.X + (bounds.Width - width * scale) / 2.0;
        var offsetY = bounds.Y + (bounds.Height - height * scale) / 2.0;

        var random = new Random(42);
        var pen = new Pen(Brushes.Gray, 0.5);

        foreach (var region in regions)
        {
            if (region.Polygon.Count < 3)
            {
                continue;
            }

            var color = GetColorForIndex(random.Next());
            var brush = new SolidColorBrush(color, 0.8);

            var geometry = new StreamGeometry();
            using (var geometryContext = geometry.Open())
            {
                var points = region.Polygon;

                Point Transform(PointF p)
                {
                    var x = offsetX + (p.X - minX) * scale;
                    var y = offsetY + (p.Y - minY) * scale;
                    return new Point(x, y);
                }

                geometryContext.BeginFigure(Transform(points[0]), isFilled: true);
                for (var i = 1; i < points.Count; i++)
                {
                    geometryContext.LineTo(Transform(points[i]));
                }

                geometryContext.EndFigure(isClosed: true);
            }

            context.DrawGeometry(brush, pen, geometry);
        }
    }

    private static Color GetColorForIndex(int value)
    {
        // Simple deterministic palette based on value
        var colors = new[]
        {
            Colors.DodgerBlue,
            Colors.ForestGreen,
            Colors.SteelBlue,
            Colors.SandyBrown,
            Colors.MediumOrchid,
            Colors.Goldenrod,
            Colors.Teal
        };

        var index = Math.Abs(value) % colors.Length;
        return colors[index];
    }
}
