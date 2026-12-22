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
    private const string Maximize2Path =
        "M15 3 H21 V9 M9 21 H3 V15 M21 3 L14 10 M3 21 L10 14";
    private const string Minimize2Path =
        "M4 14 H10 V20 M20 10 H14 V4 M14 10 L21 3 M3 21 L10 14";
    private const string CaptionsPath =
        "M3 5 H21 A2 2 0 0 1 21 19 H3 A2 2 0 0 1 3 5 Z M7 15 H11 M15 15 H17 M7 11 H9 M13 11 H17";
    private const string MusicPath =
        "M9 18 V5 L21 3 V16 M9 18 A3 3 0 1 1 6 15 A3 3 0 0 1 9 18 Z M21 16 A3 3 0 1 1 18 13 A3 3 0 0 1 21 16 Z";
    private const string RotateScreenPath =
        "M5 11 H15 A2 2 0 0 1 17 13 V19 A2 2 0 0 1 15 21 H5 A2 2 0 0 1 3 19 V13 A2 2 0 0 1 5 11 Z " +
        "M14 14.5 V17.5 " +
        "M11 8 V5 A2 2 0 0 1 13 3 H19 A2 2 0 0 1 21 5 V16 A2 2 0 0 1 19 18 " +
        "M9 3.5 A6 6 0 0 0 4 8 " +
        "M3.5 5.2 L4 8 L6.8 7.5";
    private const string ArrowLeftPath =
        "M19 12 H5 M12 19 L5 12 L12 5";

    public static Control CreatePlay(IBrush brush, double size = 16) =>
        CreateStrokeIcon(PlayPath, brush, size, filled: true, margin: new Thickness(1.5, 0, 0, 0));

    public static Control CreatePause(IBrush brush, double size = 16) =>
        CreateStrokeIcon(PausePath, brush, size, filled: true);

    public static Control CreateVolumeOn(IBrush brush, double size = 16) =>
        CreateStrokeIcon(Volume2Path, brush, size, filled: false);

    public static Control CreateVolumeMuted(IBrush brush, double size = 16) =>
        CreateStrokeIcon(VolumeXPath, brush, size, filled: false);

    public static Control CreateMaximize(IBrush brush, double size = 14) =>
        CreateStrokeIcon(Maximize2Path, brush, size, filled: false);

    public static Control CreateMinimize(IBrush brush, double size = 14) =>
        CreateStrokeIcon(Minimize2Path, brush, size, filled: false);

    public static Control CreateCaptions(IBrush brush, double size = 14) =>
        CreateStrokeIcon(CaptionsPath, brush, size, filled: false);

    public static Control CreateMusic(IBrush brush, double size = 18) =>
        CreateStrokeIcon(MusicPath, brush, size, filled: false);

    public static Control CreateRotateScreen(IBrush brush, double size = 15) =>
        CreateStrokeIcon(RotateScreenPath, brush, size, filled: false);

    public static Control CreateArrowLeft(IBrush brush, double size = 18) =>
        CreateStrokeIcon(ArrowLeftPath, brush, size, filled: false);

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
