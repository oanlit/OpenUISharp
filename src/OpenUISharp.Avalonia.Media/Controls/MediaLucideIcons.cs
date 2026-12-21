using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PathShape = Avalonia.Controls.Shapes.Path;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Crisp 24x24 Lucide vector icons for <see cref="AudioPlayerControl"/> and <see cref="VideoPlayerControl"/>.
/// </summary>
internal static class MediaLucideIcons
{
    private const string PlayPath = "M6 3 L20 12 L6 21 Z";
    private const string PausePath = "M6 4 H10 V20 H6 Z M14 4 H18 V20 H14 Z";
    private const string Volume2Path =
        "M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z " +
        "M16 9a5 5 0 0 1 0 6 " +
        "M19.364 18.364a9 9 0 0 0 0-12.728";
    private const string VolumeXPath =
        "M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z " +
        "M22 9 L16 15 M16 9 L22 15";

    public static Control CreatePlay(IBrush brush, double size = 16) =>
        CreateStrokeIcon(PlayPath, brush, size, filled: true, margin: new Thickness(1.5, 0, 0, 0));

    public static Control CreatePause(IBrush brush, double size = 16) =>
        CreateStrokeIcon(PausePath, brush, size, filled: true);

    public static Control CreateVolumeOn(IBrush brush, double size = 16) =>
        CreateStrokeIcon(Volume2Path, brush, size, filled: false);

    public static Control CreateVolumeMuted(IBrush brush, double size = 16) =>
        CreateStrokeIcon(VolumeXPath, brush, size, filled: false);

    private static Viewbox CreateStrokeIcon(string data, IBrush brush, double size, bool filled, Thickness margin = default)
    {
        Geometry? geometry = null;
        try
        {
            geometry = Geometry.Parse(data);
        }
        catch (InvalidOperationException)
        {
            // Headless unit-test environment without Avalonia IPlatformRenderInterface.
        }

        var canvas = new Canvas
        {
            Width = 24,
            Height = 24
        };

        if (geometry is not null)
        {
            canvas.Children.Add(new PathShape
            {
                Data = geometry,
                Stroke = brush,
                Fill = filled ? brush : null,
                StrokeThickness = 2.0,
                StrokeLineCap = PenLineCap.Round,
                StrokeJoin = PenLineJoin.Round
            });
        }

        return new Viewbox
        {
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            Margin = margin,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = canvas
        };
    }
}
