using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Ranked horizontal progress bar leaderboard with interactive sort toggle.</summary>
public sealed class LeaderboardChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<RankedEntry>> ItemsProperty =
        AvaloniaProperty.Register<LeaderboardChart, IReadOnlyList<RankedEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<LeaderboardChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<string> GoodWhenProperty =
        AvaloniaProperty.Register<LeaderboardChart, string>(nameof(GoodWhen), "up");

    public static readonly StyledProperty<int?> LimitProperty =
        AvaloniaProperty.Register<LeaderboardChart, int?>(nameof(Limit));

    public static readonly StyledProperty<bool> SortDescendingProperty =
        AvaloniaProperty.Register<LeaderboardChart, bool>(nameof(SortDescending), true);

    static LeaderboardChart()
    {
        RebuildOnChanged<LeaderboardChart>(ItemsProperty);
        RebuildOnChanged<LeaderboardChart>(FormatProperty);
        RebuildOnChanged<LeaderboardChart>(GoodWhenProperty);
        RebuildOnChanged<LeaderboardChart>(LimitProperty);
        RebuildOnChanged<LeaderboardChart>(SortDescendingProperty);
    }

    public IReadOnlyList<RankedEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public string GoodWhen { get => GetValue(GoodWhenProperty); set => SetValue(GoodWhenProperty, value); }
    public int? Limit { get => GetValue(LimitProperty); set => SetValue(LimitProperty, value); }
    public bool SortDescending { get => GetValue(SortDescendingProperty); set => SetValue(SortDescendingProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderLeaderboardCore(
            Items.Select(x => new DashboardLibrary.RankedListEntry(x.Label, x.Value, x.Previous)).ToList(),
            ResolveFormatValue(Format),
            (GoodWhen ?? "up").ToLowerInvariant(),
            Limit,
            SortDescending,
            palette);
}
