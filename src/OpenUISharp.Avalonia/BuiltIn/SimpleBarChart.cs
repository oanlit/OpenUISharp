using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.BuiltIn;

public sealed record BarChartSeriesData(string Name, IReadOnlyList<double> Values, Color? Color = null);

/// <summary>
/// Native lightweight Avalonia bar chart styled with OpenUI's Intelligent UI 6-color palette
/// (`#0285ff`, `#00a67d`, `#8b5cf6`, `#f4a340`, `#e46d91`, `#4b9ca6`) and neutral surface tokens.
/// </summary>
public sealed class SimpleBarChart : Border
{
    public SimpleBarChart(
        IReadOnlyList<string> labels,
        IReadOnlyList<BarChartSeriesData> series,
        OpenUITheme theme,
        string? title = null)
    {
        CornerRadius = theme.RadiusXl;
        Padding = new Thickness(16);
        BorderThickness = new Thickness(1);
        BorderBrush = OpenUITheme.Brush(theme.BorderDefault);
        Background = OpenUITheme.Brush(theme.Surface);
        BoxShadow = theme.CardShadow;

        var outer = new StackPanel { Spacing = 12 };

        if (!string.IsNullOrWhiteSpace(title))
        {
            outer.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14.5,
                FontWeight = FontWeight.SemiBold,
                Foreground = OpenUITheme.Brush(theme.TextPrimary)
            });
        }

        // Legend row
        if (series.Count > 0)
        {
            var legend = new WrapPanel { Orientation = Orientation.Horizontal };
            for (var s = 0; s < series.Count; s++)
            {
                var color = series[s].Color ?? theme.ChartPalette[s % theme.ChartPalette.Count];
                var item = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Margin = new Thickness(0, 0, 14, 2),
                    VerticalAlignment = VerticalAlignment.Center
                };
                item.Children.Add(new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(999),
                    Background = OpenUITheme.Brush(color),
                    VerticalAlignment = VerticalAlignment.Center
                });
                item.Children.Add(new TextBlock
                {
                    Text = series[s].Name,
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(theme.TextSecondary),
                    VerticalAlignment = VerticalAlignment.Center
                });
                legend.Children.Add(item);
            }
            outer.Children.Add(legend);
        }

        var maxVal = series.SelectMany(s => s.Values).DefaultIfEmpty(0d).Max();
        if (maxVal <= 0d) maxVal = 1d;

        const double maxBarHeight = 152d;
        var count = Math.Max(labels.Count, series.Select(s => s.Values.Count).DefaultIfEmpty(0).Max());

        if (count == 0)
        {
            outer.Children.Add(new TextBlock
            {
                Text = "Waiting for chart data...",
                FontSize = 12,
                Foreground = OpenUITheme.Brush(theme.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24)
            });
        }
        else
        {
            var grid = new Grid { ColumnSpacing = 10 };
            for (var i = 0; i < count; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            for (var i = 0; i < count; i++)
            {
                var barsPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Height = maxBarHeight + 24
                };

                for (var s = 0; s < series.Count; s++)
                {
                    var val = i < series[s].Values.Count ? series[s].Values[i] : 0d;
                    var ratio = Math.Clamp(val / maxVal, 0d, 1d);
                    var barHeight = Math.Max(5d, ratio * maxBarHeight);
                    var color = series[s].Color ?? theme.ChartPalette[s % theme.ChartPalette.Count];

                    var barCol = new StackPanel
                    {
                        Spacing = 4,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };

                    barCol.Children.Add(new TextBlock
                    {
                        Text = FormatShortNumber(val),
                        FontSize = 11,
                        Foreground = OpenUITheme.Brush(theme.TextSecondary),
                        HorizontalAlignment = HorizontalAlignment.Center
                    });

                    var bar = new Border
                    {
                        Width = series.Count > 1 ? 18 : 34,
                        Height = barHeight,
                        CornerRadius = new CornerRadius(6, 6, 3, 3),
                        Background = OpenUITheme.Brush(color),
                        HorizontalAlignment = HorizontalAlignment.Center
                    };
                    ToolTip.SetTip(bar, $"{series[s].Name}: {val.ToString("N0", CultureInfo.InvariantCulture)}");
                    barCol.Children.Add(bar);

                    barsPanel.Children.Add(barCol);
                }

                Grid.SetColumn(barsPanel, i);
                Grid.SetRow(barsPanel, 0);
                grid.Children.Add(barsPanel);

                var labelText = new TextBlock
                {
                    Text = i < labels.Count ? labels[i] : $"#{i + 1}",
                    FontSize = 11.5,
                    Foreground = OpenUITheme.Brush(theme.TextSecondary),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 8, 0, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(labelText, i);
                Grid.SetRow(labelText, 1);
                grid.Children.Add(labelText);
            }

            // Subtle baseline separator between bars and labels
            var chartBody = new StackPanel { Spacing = 0 };
            chartBody.Children.Add(grid);
            outer.Children.Add(chartBody);
        }

        Child = outer;
    }

    private static string FormatShortNumber(double value) => Math.Abs(value) switch
    {
        >= 1_000_000 => $"{value / 1_000_000:0.#}M",
        >= 10_000 => $"{value / 1_000:0.#}K",
        _ => value.ToString("0.##", CultureInfo.InvariantCulture)
    };
}
