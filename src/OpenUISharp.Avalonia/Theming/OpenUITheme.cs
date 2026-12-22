using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace OpenUISharp.Avalonia.Theming;

/// <summary>
/// Design tokens modeled directly on OpenUI's `@openuidev/react-components` and
/// `@openuidev/intelligent-ui-library` light &amp; dark themes.
/// </summary>
public sealed record OpenUITheme
{
    public bool IsDark { get; init; }

    // Surfaces
    public required Color Background { get; init; }
    public required Color Surface { get; init; }
    public required Color SurfaceSunk { get; init; }
    public required Color SurfaceSunkDeep { get; init; }
    public required Color SurfaceElevated { get; init; }

    // Borders
    public required Color BorderDefault { get; init; }
    public required Color BorderInteractive { get; init; }
    public required Color BorderEmphasis { get; init; }

    // Text
    public required Color TextPrimary { get; init; }
    public required Color TextSecondary { get; init; }
    public required Color TextMuted { get; init; }

    // Primary / Inverted Action (OpenUI charcoal in light, off-white in dark)
    public required Color PrimaryActionBg { get; init; }
    public required Color PrimaryActionFg { get; init; }

    // Brand Accent (OpenUI Intelligent UI blue)
    public required Color Accent { get; init; }
    public required Color AccentFg { get; init; }

    // Chat user bubble (subtle neutral tint)
    public required Color ChatUserBubbleBg { get; init; }
    public required Color ChatUserBubbleFg { get; init; }

    // Semantic tints (12% - 16% translucent fills + high-contrast text)
    public required Color InfoBg { get; init; }
    public required Color InfoBorder { get; init; }
    public required Color InfoFg { get; init; }

    public required Color SuccessBg { get; init; }
    public required Color SuccessBorder { get; init; }
    public required Color SuccessFg { get; init; }

    public required Color WarningBg { get; init; }
    public required Color WarningBorder { get; init; }
    public required Color WarningFg { get; init; }

    public required Color DangerBg { get; init; }
    public required Color DangerBorder { get; init; }
    public required Color DangerFg { get; init; }

    public required Color PurpleBg { get; init; }
    public required Color PurpleFg { get; init; }

    public required Color PinkBg { get; init; }
    public required Color PinkFg { get; init; }

    // Intelligent UI 6-color chart palette
    public required IReadOnlyList<Color> ChartPalette { get; init; }

    // Corner radii
    public CornerRadius RadiusSm { get; init; } = new(6);
    public CornerRadius RadiusMd { get; init; } = new(10);
    public CornerRadius RadiusLg { get; init; } = new(12);
    public CornerRadius RadiusXl { get; init; } = new(14);

    public BoxShadows CardShadow { get; init; }
    public BoxShadows PillShadow { get; init; }

    private static readonly Color[] IntelligentChartPalette =
    [
        Color.Parse("#0285FF"), // intelligentChart1
        Color.Parse("#00A67D"), // intelligentChart2
        Color.Parse("#8B5CF6"), // intelligentChart3
        Color.Parse("#F4A340"), // intelligentChart4
        Color.Parse("#E46D91"), // intelligentChart5
        Color.Parse("#4B9CA6")  // intelligentChart6
    ];

    public static OpenUITheme Light { get; } = new()
    {
        IsDark = false,
        Background = Color.Parse("#F7F7F7"),      // neutral-100
        Surface = Color.Parse("#FFFFFF"),         // neutral-25
        SurfaceSunk = Color.Parse("#0A171717"),   // 4% neutral overlay
        SurfaceSunkDeep = Color.Parse("#14171717"),
        SurfaceElevated = Color.Parse("#FFFFFF"),

        BorderDefault = Color.Parse("#14171717"),     // ~8% neutral border
        BorderInteractive = Color.Parse("#21171717"), // ~13% neutral border
        BorderEmphasis = Color.Parse("#4D171717"),

        TextPrimary = Color.Parse("#171717"),     // neutral-1000
        TextSecondary = Color.Parse("#99171717"), // 60% neutral-1000
        TextMuted = Color.Parse("#66171717"),

        PrimaryActionBg = Color.Parse("#171717"),
        PrimaryActionFg = Color.Parse("#FAFAFA"),

        Accent = Color.Parse("#0285FF"),
        AccentFg = Color.Parse("#FFFFFF"),

        ChatUserBubbleBg = Color.Parse("#14171717"), // 8% neutral
        ChatUserBubbleFg = Color.Parse("#171717"),

        InfoBg = Color.Parse("#1F0285FF"),
        InfoBorder = Color.Parse("#260285FF"),
        InfoFg = Color.Parse("#0369A1"),

        SuccessBg = Color.Parse("#1F00A67D"),
        SuccessBorder = Color.Parse("#2B00A67D"),
        SuccessFg = Color.Parse("#047857"),

        WarningBg = Color.Parse("#29F4A340"),
        WarningBorder = Color.Parse("#45F4A340"),
        WarningFg = Color.Parse("#9A5B08"),

        DangerBg = Color.Parse("#1FE11D48"),
        DangerBorder = Color.Parse("#2EE11D48"),
        DangerFg = Color.Parse("#BE123C"),

        PurpleBg = Color.Parse("#1F8B5CF6"),
        PurpleFg = Color.Parse("#6D28D9"),

        PinkBg = Color.Parse("#1FE46D91"),
        PinkFg = Color.Parse("#BE185D"),

        ChartPalette = IntelligentChartPalette,
        CardShadow = new BoxShadows(new BoxShadow
        {
            OffsetX = 0,
            OffsetY = 1,
            Blur = 4,
            Spread = 0,
            Color = Color.Parse("#0E000000")
        }),
        PillShadow = new BoxShadows(new BoxShadow
        {
            OffsetX = 0,
            OffsetY = 1,
            Blur = 2,
            Spread = 0,
            Color = Color.Parse("#14000000")
        })
    };

    public static OpenUITheme Dark { get; } = new()
    {
        IsDark = true,
        Background = Color.Parse("#121212"),      // neutral-950
        Surface = Color.Parse("#1C1C1C"),         // neutral-900
        SurfaceSunk = Color.Parse("#0DFFFFFF"),   // 5% white overlay
        SurfaceSunkDeep = Color.Parse("#17FFFFFF"),
        SurfaceElevated = Color.Parse("#262626"),

        BorderDefault = Color.Parse("#17FFFFFF"),     // ~9% white border
        BorderInteractive = Color.Parse("#24FFFFFF"), // ~14% white border
        BorderEmphasis = Color.Parse("#59FFFFFF"),

        TextPrimary = Color.Parse("#F5F5F5"),     // neutral-50
        TextSecondary = Color.Parse("#99F5F5F5"), // 60% neutral-50
        TextMuted = Color.Parse("#66F5F5F5"),

        PrimaryActionBg = Color.Parse("#F5F5F5"),
        PrimaryActionFg = Color.Parse("#171717"),

        Accent = Color.Parse("#3B9EFF"),
        AccentFg = Color.Parse("#FFFFFF"),

        ChatUserBubbleBg = Color.Parse("#1AFFFFFF"), // ~10% white
        ChatUserBubbleFg = Color.Parse("#F5F5F5"),

        InfoBg = Color.Parse("#240285FF"),
        InfoBorder = Color.Parse("#400285FF"),
        InfoFg = Color.Parse("#7CC4FF"),

        SuccessBg = Color.Parse("#2400A67D"),
        SuccessBorder = Color.Parse("#4000A67D"),
        SuccessFg = Color.Parse("#5EEAD4"),

        WarningBg = Color.Parse("#29F4A340"),
        WarningBorder = Color.Parse("#4DF4A340"),
        WarningFg = Color.Parse("#FCD34D"),

        DangerBg = Color.Parse("#26F43F5E"),
        DangerBorder = Color.Parse("#45F43F5E"),
        DangerFg = Color.Parse("#FDA4AF"),

        PurpleBg = Color.Parse("#248B5CF6"),
        PurpleFg = Color.Parse("#C4B5FD"),

        PinkBg = Color.Parse("#24E46D91"),
        PinkFg = Color.Parse("#F9A8D4"),

        ChartPalette = IntelligentChartPalette,
        CardShadow = new BoxShadows(new BoxShadow
        {
            OffsetX = 0,
            OffsetY = 2,
            Blur = 8,
            Spread = 0,
            Color = Color.Parse("#33000000")
        }),
        PillShadow = new BoxShadows(new BoxShadow
        {
            OffsetX = 0,
            OffsetY = 1,
            Blur = 3,
            Spread = 0,
            Color = Color.Parse("#40000000")
        })
    };

    public static OpenUITheme Resolve(bool isDark) => isDark ? Dark : Light;

    public static SolidColorBrush Brush(Color color) => new(color);

    /// <summary>
    /// Resolves an Intelligent UI semantic color token or CSS color string (`#hex`, named colors, `transparent`)
    /// into an Avalonia <see cref="Color"/>.
    /// </summary>
    public Color ResolveColor(string? token, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(token)) return fallback;
        var key = token.Trim().ToLowerInvariant();
        return key switch
        {
            "none" or "transparent" => Colors.Transparent,
            "ink" or "primary" => TextPrimary,
            "secondary" or "muted" => TextSecondary,
            "faint" or "neutral" => TextMuted,
            "canvas" or "bg" or "background" => Background,
            "accent" or "brand" or "blue" => Accent,
            // In `@openuidev/intelligent-ui-library`, `info` resolves to `ink` (`TextPrimary`)
            "info" => TextPrimary,
            "success" or "green" => SuccessFg,
            "warning" or "amber" or "orange" => WarningFg,
            "danger" or "error" or "red" => DangerFg,
            "purple" or "violet" => PurpleFg,
            "pink" or "rose" => PinkFg,
            "surface" or "card" => SurfaceSunk,
            "surface-strong" => SurfaceSunkDeep,
            "soft" or "subtle" or "sunk" => SurfaceSunk,
            "border" => BorderDefault,
            "chart1" or "chart-1" => ChartPalette[0],
            "chart2" or "chart-2" => ChartPalette[1],
            "chart3" or "chart-3" => ChartPalette[2],
            "chart4" or "chart-4" => ChartPalette[3],
            "chart5" or "chart-5" => ChartPalette[4],
            "chart6" or "chart-6" => ChartPalette[5],
            "white" => Colors.White,
            "black" => Colors.Black,
            _ => TryParseCssColor(token, out var parsed) ? parsed : fallback
        };
    }

    /// <summary>
    /// Resolves background tokens where semantic colors map to soft surface tints (e.g. `Box(background: "info")`).
    /// </summary>
    public Color ResolveBackgroundColor(string? token, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(token)) return fallback;
        var key = token.Trim().ToLowerInvariant();
        return key switch
        {
            "none" or "transparent" => Colors.Transparent,
            "canvas" or "bg" or "background" => Background,
            "surface" or "soft" or "subtle" or "muted" or "neutral" or "sunk" => SurfaceSunk,
            "surface-strong" => SurfaceSunkDeep,
            "card" or "elevated" => SurfaceElevated,
            "border" => BorderDefault,
            "ink" or "primary" => PrimaryActionBg,
            "accent" => Accent,
            // In `@openuidev/intelligent-ui-library`, `infoSoft` is a 6% ink neutral wash
            "info" => Color.FromArgb(IsDark ? (byte)20 : (byte)15, TextPrimary.R, TextPrimary.G, TextPrimary.B),
            "success" => SuccessBg,
            "warning" => WarningBg,
            "danger" or "error" => DangerBg,
            "purple" => PurpleBg,
            "pink" => PinkBg,
            _ => ResolveColor(token, fallback)
        };
    }

    public CornerRadius ResolveRadius(string? radius, CornerRadius? fallback = null)
    {
        if (string.IsNullOrWhiteSpace(radius)) return fallback ?? RadiusMd;
        return radius.Trim().ToLowerInvariant() switch
        {
            "none" or "0" => new CornerRadius(0),
            "xs" => new CornerRadius(4),
            "sm" => RadiusSm,
            "md" => RadiusMd,
            "lg" => RadiusLg,
            "xl" => RadiusXl,
            "full" or "pill" => new CornerRadius(999),
            _ => double.TryParse(radius.Trim().TrimEnd('p', 'x'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? new CornerRadius(Math.Max(0, n)) : (fallback ?? RadiusMd)
        };
    }

    public static bool TryParseCssColor(string input, out Color color)
    {
        var trimmed = input.Trim();
        if (Color.TryParse(trimmed, out color))
            return true;

        // Handle 3-digit hex (#RGB)
        if (trimmed.StartsWith('#') && trimmed.Length == 4)
        {
            var expanded = $"#{trimmed[1]}{trimmed[1]}{trimmed[2]}{trimmed[2]}{trimmed[3]}{trimmed[3]}";
            if (Color.TryParse(expanded, out color))
                return true;
        }

        // Handle rgb(r, g, b) or rgba(r, g, b, a)
        if (trimmed.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase))
        {
            var inner = trimmed[(trimmed.IndexOf('(') + 1)..].TrimEnd(')');
            var parts = inner.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3 &&
                double.TryParse(parts[0], System.Globalization.CultureInfo.InvariantCulture, out var r) &&
                double.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var g) &&
                double.TryParse(parts[2], System.Globalization.CultureInfo.InvariantCulture, out var b))
            {
                var a = 255.0;
                if (parts.Length >= 4 && double.TryParse(parts[3], System.Globalization.CultureInfo.InvariantCulture, out var alpha))
                    a = alpha <= 1.0 ? alpha * 255.0 : alpha;
                color = Color.FromArgb(
                    (byte)Math.Clamp(Math.Round(a), 0, 255),
                    (byte)Math.Clamp(Math.Round(r), 0, 255),
                    (byte)Math.Clamp(Math.Round(g), 0, 255),
                    (byte)Math.Clamp(Math.Round(b), 0, 255));
                return true;
            }
        }

        color = default;
        return false;
    }

    /// <summary>
    /// Installs OpenUISharp's minimalist thin pill <c>ScrollBar</c>
    /// theme across an <see cref="Application"/> or host control tree.
    /// </summary>
    public static void ApplyMinimalScrollBars(Application app) =>
        BuiltIn.OpenUIControlChrome.ApplyMinimalScrollBars(app.Styles);
}
