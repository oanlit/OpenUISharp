using System.Globalization;

namespace OpenUISharp.Register.Interface;

/// <summary>
/// Framework-agnostic ARGB color value used by <see cref="OpenUIThemeTokens"/>.
/// </summary>
public readonly record struct OpenUIColor(byte A, byte R, byte G, byte B)
{
    public static OpenUIColor FromRgb(byte r, byte g, byte b) => new(255, r, g, b);

    /// <summary>Parses a <c>#RGB</c>, <c>#RRGGBB</c>, or <c>#AARRGGBB</c> hex color string.</summary>
    public static OpenUIColor FromHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return default;

        var s = hex.AsSpan().Trim();
        if (s.Length > 0 && s[0] == '#')
            s = s[1..];

        if (s.Length == 6 && uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            return new OpenUIColor(255, (byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));
        }

        if (s.Length == 8 && uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var argb))
        {
            return new OpenUIColor((byte)((argb >> 24) & 0xFF), (byte)((argb >> 16) & 0xFF), (byte)((argb >> 8) & 0xFF), (byte)(argb & 0xFF));
        }

        if (s.Length == 3 && uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var shortRgb))
        {
            var r = (byte)(((shortRgb >> 8) & 0xF) * 17);
            var g = (byte)(((shortRgb >> 4) & 0xF) * 17);
            var b = (byte)((shortRgb & 0xF) * 17);
            return new OpenUIColor(255, r, g, b);
        }

        return default;
    }

    /// <summary>Formats this color as CSS Color Level 4 <c>#RRGGBB</c> (when opaque) or <c>#RRGGBBAA</c>.</summary>
    public string ToCssHex() => A == 255
        ? $"#{R:X2}{G:X2}{B:X2}"
        : $"#{R:X2}{G:X2}{B:X2}{A:X2}";
}

/// <summary>
/// Framework-agnostic semantic theme tokens passed to registered OpenUI component factories.
/// Controls in standalone UI packages can consume these tokens directly or fall back to
/// <see cref="Light"/> / <see cref="Dark"/> when used outside an OpenUI host.
/// </summary>
public sealed record OpenUIThemeTokens
{
    public bool IsDark { get; init; }
    public OpenUIColor Surface { get; init; }
    public OpenUIColor SurfaceSunk { get; init; }
    public OpenUIColor BorderDefault { get; init; }
    public OpenUIColor BorderInteractive { get; init; }
    public OpenUIColor TextPrimary { get; init; }
    public OpenUIColor TextSecondary { get; init; }
    public OpenUIColor TextMuted { get; init; }
    public OpenUIColor PrimaryActionBg { get; init; }
    public OpenUIColor PrimaryActionFg { get; init; }
    public OpenUIColor Accent { get; init; }
    public OpenUIColor InfoBg { get; init; }
    public OpenUIColor InfoFg { get; init; }
    public OpenUIColor WarningBg { get; init; }
    public OpenUIColor WarningFg { get; init; }
    public OpenUIColor DangerBg { get; init; }
    public OpenUIColor DangerFg { get; init; }
    public double RadiusMd { get; init; } = 8.0;
    public double RadiusLg { get; init; } = 12.0;

    public static OpenUIThemeTokens Light { get; } = new()
    {
        IsDark = false,
        Surface = OpenUIColor.FromHex("#FFFFFF"),
        SurfaceSunk = OpenUIColor.FromHex("#F4F4F5"),
        BorderDefault = OpenUIColor.FromHex("#E4E4E7"),
        BorderInteractive = OpenUIColor.FromHex("#D4D4D8"),
        TextPrimary = OpenUIColor.FromHex("#09090B"),
        TextSecondary = OpenUIColor.FromHex("#52525B"),
        TextMuted = OpenUIColor.FromHex("#71717A"),
        PrimaryActionBg = OpenUIColor.FromHex("#18181B"),
        PrimaryActionFg = OpenUIColor.FromHex("#FAFAFA"),
        Accent = OpenUIColor.FromHex("#2563EB"),
        InfoBg = OpenUIColor.FromHex("#EFF6FF"),
        InfoFg = OpenUIColor.FromHex("#1D4ED8"),
        WarningBg = OpenUIColor.FromHex("#FFFBEB"),
        WarningFg = OpenUIColor.FromHex("#B45309"),
        DangerBg = OpenUIColor.FromHex("#FEF2F2"),
        DangerFg = OpenUIColor.FromHex("#B91C1C"),
        RadiusMd = 8.0,
        RadiusLg = 12.0
    };

    public static OpenUIThemeTokens Dark { get; } = new()
    {
        IsDark = true,
        Surface = OpenUIColor.FromHex("#18181B"),
        SurfaceSunk = OpenUIColor.FromHex("#27272A"),
        BorderDefault = OpenUIColor.FromHex("#27272A"),
        BorderInteractive = OpenUIColor.FromHex("#3F3F46"),
        TextPrimary = OpenUIColor.FromHex("#FAFAFA"),
        TextSecondary = OpenUIColor.FromHex("#A1A1AA"),
        TextMuted = OpenUIColor.FromHex("#71717A"),
        PrimaryActionBg = OpenUIColor.FromHex("#FAFAFA"),
        PrimaryActionFg = OpenUIColor.FromHex("#18181B"),
        Accent = OpenUIColor.FromHex("#60A5FA"),
        InfoBg = OpenUIColor.FromHex("#172554"),
        InfoFg = OpenUIColor.FromHex("#93C5FD"),
        WarningBg = OpenUIColor.FromHex("#451A03"),
        WarningFg = OpenUIColor.FromHex("#FCD34D"),
        DangerBg = OpenUIColor.FromHex("#450A0A"),
        DangerFg = OpenUIColor.FromHex("#FCA5A5"),
        RadiusMd = 8.0,
        RadiusLg = 12.0
    };

    public static OpenUIThemeTokens Resolve(bool isDark) => isDark ? Dark : Light;
}
