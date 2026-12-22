using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Service uptime status timeline across periods.</summary>
public sealed class StatusTimelineChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<string>> LabelsProperty =
        AvaloniaProperty.Register<StatusTimelineChart, IReadOnlyList<string>>(nameof(Labels), []);

    public static readonly StyledProperty<IReadOnlyList<string>> PeriodsProperty =
        AvaloniaProperty.Register<StatusTimelineChart, IReadOnlyList<string>>(nameof(Periods), []);

    public static readonly StyledProperty<IReadOnlyList<string?>> StatesProperty =
        AvaloniaProperty.Register<StatusTimelineChart, IReadOnlyList<string?>>(nameof(States), []);

    static StatusTimelineChart()
    {
        RebuildOnChanged<StatusTimelineChart>(LabelsProperty);
        RebuildOnChanged<StatusTimelineChart>(PeriodsProperty);
        RebuildOnChanged<StatusTimelineChart>(StatesProperty);
    }

    public IReadOnlyList<string> Labels { get => GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }
    public IReadOnlyList<string> Periods { get => GetValue(PeriodsProperty); set => SetValue(PeriodsProperty, value); }
    public IReadOnlyList<string?> States { get => GetValue(StatesProperty); set => SetValue(StatesProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderStatusTimelineCore(Labels.ToList(), Periods.ToList(), States.ToList(), palette);
}
