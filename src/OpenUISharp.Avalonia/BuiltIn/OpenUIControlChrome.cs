using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using OpenUISharp.Avalonia.Theming;
using PathShape = Avalonia.Controls.Shapes.Path;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Shared chrome helpers for Intelligent UI controls:
/// 1) Clean `ControlTheme(typeof(Button))` bypassing `FluentTheme`'s `:pointerover` / `:disabled`
///    ContentPresenter background overrides so no square gray boxes ever appear.
/// 2) Crisp 24x24 Lucide vector SVG path icons.
/// </summary>
internal static class OpenUIControlChrome
{
    private static readonly ControlTheme CleanButtonTheme = CreateCleanButtonControlTheme();

    public static Button CreateStyledButton(
        object content,
        Color normalBg,
        Color hoverBg,
        Color pressedBg,
        Color fg,
        Color border,
        CornerRadius cornerRadius,
        Thickness borderThickness,
        Thickness padding,
        double minHeight = 36,
        bool isEnabled = true,
        HorizontalAlignment horizontalAlignment = HorizontalAlignment.Left,
        Color? hoverFg = null)
    {
        var btn = new Button
        {
            Theme = CleanButtonTheme,
            Content = content,
            Background = OpenUITheme.Brush(normalBg),
            Foreground = OpenUITheme.Brush(fg),
            BorderBrush = OpenUITheme.Brush(border),
            BorderThickness = borderThickness,
            CornerRadius = cornerRadius,
            Padding = padding,
            MinHeight = minHeight,
            IsEnabled = isEnabled,
            HorizontalAlignment = horizontalAlignment,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        ApplyInteractiveStyles(btn, normalBg, hoverBg, pressedBg, fg, hoverFg ?? fg);
        return btn;
    }

    public static void ApplyInteractiveStyles(
        Button btn,
        Color normalBg,
        Color hoverBg,
        Color pressedBg,
        Color normalFg,
        Color hoverFg)
    {
        btn.Styles.Clear();

        var hoverStyle = new Style(x => x.OfType<Button>().Class(":pointerover"));
        hoverStyle.Setters.Add(new Setter(TemplatedControl.BackgroundProperty, OpenUITheme.Brush(hoverBg)));
        hoverStyle.Setters.Add(new Setter(TemplatedControl.ForegroundProperty, OpenUITheme.Brush(hoverFg)));
        btn.Styles.Add(hoverStyle);

        var pressedStyle = new Style(x => x.OfType<Button>().Class(":pressed"));
        pressedStyle.Setters.Add(new Setter(TemplatedControl.BackgroundProperty, OpenUITheme.Brush(pressedBg)));
        pressedStyle.Setters.Add(new Setter(TemplatedControl.ForegroundProperty, OpenUITheme.Brush(hoverFg)));
        btn.Styles.Add(pressedStyle);

        var disabledStyle = new Style(x => x.OfType<Button>().Class(":disabled"));
        disabledStyle.Setters.Add(new Setter(Visual.OpacityProperty, 0.4));
        btn.Styles.Add(disabledStyle);
    }

    private static ControlTheme CreateCleanButtonControlTheme()
    {
        var theme = new ControlTheme(typeof(Button));
        var template = new FuncControlTemplate<Button>((parent, _) => new Border
        {
            Name = "PART_OpenUIBorder",
            [!Border.BackgroundProperty] = parent[!TemplatedControl.BackgroundProperty],
            [!Border.BorderBrushProperty] = parent[!TemplatedControl.BorderBrushProperty],
            [!Border.BorderThicknessProperty] = parent[!TemplatedControl.BorderThicknessProperty],
            [!Border.CornerRadiusProperty] = parent[!TemplatedControl.CornerRadiusProperty],
            [!Decorator.PaddingProperty] = parent[!TemplatedControl.PaddingProperty],
            Child = new ContentPresenter
            {
                Name = "PART_OpenUIContent",
                Background = Brushes.Transparent,
                [!ContentPresenter.ContentProperty] = parent[!ContentControl.ContentProperty],
                [!ContentPresenter.ContentTemplateProperty] = parent[!ContentControl.ContentTemplateProperty],
                [!ContentPresenter.ForegroundProperty] = parent[!TemplatedControl.ForegroundProperty],
                [!ContentPresenter.HorizontalContentAlignmentProperty] = parent[!ContentControl.HorizontalContentAlignmentProperty],
                [!ContentPresenter.VerticalContentAlignmentProperty] = parent[!ContentControl.VerticalContentAlignmentProperty],
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        theme.Setters.Add(new Setter(TemplatedControl.TemplateProperty, template));
        return theme;
    }

    /// <summary>
    /// Creates a crisp centered 24x24 Lucide-style vector icon when known,
    /// falling back gracefully to a centered glyph when unknown.
    /// </summary>
    public static Control CreateLucideIcon(string? name, double size, Color color, Func<string?, string>? fallbackGlyph = null)
    {
        var pathData = LookupLucidePath(name);
        if (pathData is not null)
        {
            var path = new PathShape
            {
                Data = Geometry.Parse(pathData),
                Width = 24,
                Height = 24,
                Stroke = OpenUITheme.Brush(color),
                StrokeThickness = 2.0,
                StrokeLineCap = PenLineCap.Round,
                StrokeJoin = PenLineJoin.Round,
                Fill = Brushes.Transparent
            };

            return new Viewbox
            {
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new Canvas
                {
                    Width = 24,
                    Height = 24,
                    Children = { path }
                }
            };
        }

        return new TextBlock
        {
            Text = fallbackGlyph?.Invoke(name) ?? "•",
            FontSize = size,
            Foreground = OpenUITheme.Brush(color),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
    }

    private static string? LookupLucidePath(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        return name.Trim().ToLowerInvariant() switch
        {
            "play" => "M6 3l14 9-14 9V3z",
            "pause" => "M6 4h4v16H6z M14 4h4v16h-4z",
            "rotate-ccw" => "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8 M3 3v5h5",
            "refresh" or "refresh-cw" => "M3 12a9 9 0 0 1 9-9 9.75 9.75 0 0 1 6.74 2.74L21 8 M21 3v5h-5 M21 12a9 9 0 0 1-9 9 9.75 9.75 0 0 1-6.74-2.74L3 16 M8 16H3v5",
            "send" => "M14.536 21.686a.5.5 0 0 0 .937-.024l6.5-19a.496.496 0 0 0-.635-.635l-19 6.5a.5.5 0 0 0-.024.937l7.93 3.18a2 2 0 0 1 1.112 1.11z M21.854 2.147l-10.94 10.939",
            "check" => "M20 6L9 17l-5-5",
            "x" or "close" => "M18 6L6 18 M6 6l12 12",
            "plus" or "add" => "M5 12h14 M12 5v14",
            "minus" => "M5 12h14",
            "sparkles" => "M9.937 15.5A2 2 0 0 0 8.5 14.063l-6.135-1.582a.5.5 0 0 1 0-.962L8.5 9.936A2 2 0 0 0 9.937 8.5l1.582-6.135a.5.5 0 0 1 .963 0L14.063 8.5A2 2 0 0 0 15.5 9.937l6.135 1.581a.5.5 0 0 1 0 .964L15.5 14.063a2 2 0 0 0-1.437 1.437l-1.582 6.135a.5.5 0 0 1-.963 0z M20 3v4 M22 5h-4 M4 17v2 M5 18H3",
            "code" => "M16 18l6-6-6-6 M8 6l-6 6 6 6",
            "chart" or "bar-chart" or "bar-chart-2" => "M18 20V10 M12 20V4 M6 20v-6",
            "star" => "M12 2l3.09 6.26L22 9.27l-5 4.87 1.18 6.88L12 17.77l-6.18 3.25L7 14.14 2 9.27l6.91-1.01L12 2z",
            "search" => "M11 3a8 8 0 1 0 0 16 8 8 0 1 0 0-16z M21 21l-4.3-4.3",
            "arrow-right" => "M5 12h14 M12 5l7 7-7 7",
            "arrow-left" => "M19 12H5 M12 19l-7-7 7-7",
            "external-link" => "M15 3h6v6 M10 14L21 3 M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6",
            "info" => "M12 2a10 10 0 1 0 0 20 10 10 0 1 0 0-20z M12 16v-4 M12 8h.01",
            _ => null
        };
    }
}
