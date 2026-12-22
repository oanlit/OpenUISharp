using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.BuiltIn;

public sealed record IntelligentChartRow(string Label, double? NumericX, IReadOnlyDictionary<string, double> Values);

/// <summary>
/// Pure native Avalonia multi-type chart renderer matching `@openuidev/intelligent-ui-library`:
/// - `bar`: grouped/stacked, capped top-rounded bars, upward grow entrance, gliding column highlight.
/// - `line`: smooth monotone-X splines (`curveMonotoneX`), left-to-right reveal entrance,
///   gliding dashed crosshair, curve-riding active dots, and highlighted hover segment.
/// - `area`: smooth monotone-X splines with vertical `LinearGradientBrush` (`0.60 -> 0.0` alpha),
///   stacked/non-stacked fill, reveal entrance, gliding crosshair &amp; dots.
/// - `pie` &amp; `donut`: descending slice sort, two-ring donut with inner sunk wedge track &amp; center hole,
///   right-hand interactive stacked legend with percentages, smooth `+8px` radial pop-out,
///   animated slice dimming, and floating tooltip.
/// - `scatter`: hit-tested scatter plot with hover emphasis and tooltip.
/// </summary>
public sealed class IntelligentChartControl : UserControl
{
    public static readonly StyledProperty<string> ChartTypeProperty =
        AvaloniaProperty.Register<IntelligentChartControl, string>(nameof(ChartType), "bar");

    public static readonly StyledProperty<IReadOnlyList<IntelligentChartRow>> RowsProperty =
        AvaloniaProperty.Register<IntelligentChartControl, IReadOnlyList<IntelligentChartRow>>(nameof(Rows), []);

    public static readonly StyledProperty<IReadOnlyList<string>> SeriesKeysProperty =
        AvaloniaProperty.Register<IntelligentChartControl, IReadOnlyList<string>>(nameof(SeriesKeys), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<IntelligentChartControl, string>(nameof(Format), "number");

    public static readonly StyledProperty<bool> StackedProperty =
        AvaloniaProperty.Register<IntelligentChartControl, bool>(nameof(Stacked), false);

    public static readonly StyledProperty<double> ChartHeightProperty =
        AvaloniaProperty.Register<IntelligentChartControl, double>(nameof(ChartHeight), 240.0);

    private static readonly Dictionary<string, string> LastChartTypeByKey = new(StringComparer.Ordinal);
    private readonly OpenUITheme? _explicitTheme;
    private bool _standaloneInitialized;

    static IntelligentChartControl()
    {
        foreach (var prop in new AvaloniaProperty[]
        {
            ChartTypeProperty, RowsProperty, SeriesKeysProperty, FormatProperty, StackedProperty, ChartHeightProperty
        })
        {
            prop.Changed.AddClassHandler<IntelligentChartControl>((c, _) =>
            {
                if (c._standaloneInitialized) c.RebuildFromProperties();
            });
        }
    }

    public IntelligentChartControl()
    {
        _standaloneInitialized = true;
        ActualThemeVariantChanged += (_, _) =>
        {
            if (_standaloneInitialized && _explicitTheme is null)
                RebuildFromProperties();
        };
        RebuildFromProperties();
    }

    public string ChartType { get => GetValue(ChartTypeProperty); set => SetValue(ChartTypeProperty, value); }
    public IReadOnlyList<IntelligentChartRow> Rows { get => GetValue(RowsProperty); set => SetValue(RowsProperty, value); }
    public IReadOnlyList<string> SeriesKeys { get => GetValue(SeriesKeysProperty); set => SetValue(SeriesKeysProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public bool Stacked { get => GetValue(StackedProperty); set => SetValue(StackedProperty, value); }
    public double ChartHeight { get => GetValue(ChartHeightProperty); set => SetValue(ChartHeightProperty, value); }

    public IntelligentChartControl(
        string chartType,
        IReadOnlyList<IntelligentChartRow> rows,
        IReadOnlyList<string> seriesKeys,
        string format,
        bool stacked,
        double height,
        OpenUITheme theme)
    {
        _explicitTheme = theme;
        SetValue(ChartTypeProperty, chartType);
        SetValue(RowsProperty, rows);
        SetValue(SeriesKeysProperty, seriesKeys);
        SetValue(FormatProperty, format);
        SetValue(StackedProperty, stacked);
        SetValue(ChartHeightProperty, height);
        RebuildFromProperties();
    }

    private void RebuildFromProperties()
    {
        var chartType = (ChartType ?? "bar").ToLowerInvariant();
        var rows = Rows ?? [];
        var seriesKeys = SeriesKeys ?? [];
        var format = Format ?? "number";
        var stacked = Stacked;
        var height = ChartHeight;
        var theme = _explicitTheme ?? OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);

        var chartIdentity = $"{string.Join(",", seriesKeys)}|{rows.Count}|{rows.FirstOrDefault()?.Label}|{height:F0}";
        var shouldAnimateEntrance = true;
        if (LastChartTypeByKey.TryGetValue(chartIdentity, out var prevType) &&
            string.Equals(prevType, chartType, StringComparison.Ordinal))
        {
            // Do not replay entrance animation on unrelated reactive re-renders (e.g. slider drags)
            shouldAnimateEntrance = false;
        }
        LastChartTypeByKey[chartIdentity] = chartType;

        var isRadial = chartType is "pie" or "donut";
        Content = isRadial
            ? BuildPieOrDonutLayout(chartType == "donut", rows, seriesKeys, format, theme, shouldAnimateEntrance)
            : BuildCartesianLayout(chartType, rows, seriesKeys, format, stacked, height, theme, shouldAnimateEntrance);
    }

    private static Control BuildCartesianLayout(
        string chartType,
        IReadOnlyList<IntelligentChartRow> rows,
        IReadOnlyList<string> seriesKeys,
        string format,
        bool stacked,
        double height,
        OpenUITheme theme,
        bool animateEntrance)
    {
        var palette = theme.ChartPalette;
        var root = new StackPanel { Spacing = 8 };

        var canvas = new CartesianCanvas(chartType, rows, seriesKeys, format, stacked, theme, animateEntrance)
        {
            Height = Math.Clamp(height, 140, 640),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        // Transparent Border ensures hit-testing succeeds across all blank regions
        var hitHost = new Border
        {
            Background = Brushes.Transparent,
            Child = canvas
        };
        hitHost.PointerMoved += (_, e) => canvas.HandlePointerMoved(e.GetPosition(canvas));
        hitHost.PointerExited += (_, _) => canvas.ClearHover();

        if (chartType == "scatter" && seriesKeys.Count > 0)
        {
            var primarySeries = seriesKeys[0];
            var dotColor = palette[0];
            var tipContent = new StackPanel { Spacing = 6 };
            var tipCard = new Border
            {
                MinWidth = 128,
                Background = OpenUITheme.Brush(theme.IsDark ? theme.SurfaceElevated : theme.Surface),
                BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8),
                IsHitTestVisible = false,
                BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 6,
                    Blur = 18,
                    Color = Color.Parse(theme.IsDark ? "#66000000" : "#1F000000")
                }),
                Child = tipContent
            };
            var popup = new Popup
            {
                PlacementTarget = canvas,
                Placement = PlacementMode.AnchorAndGravity,
                PlacementAnchor = PopupAnchor.TopLeft,
                PlacementGravity = PopupGravity.BottomRight,
                IsLightDismissEnabled = false,
                IsHitTestVisible = false,
                Child = tipCard
            };
            int? lastIdx = null;
            canvas.ScatterHoverChanged += (idx, pos) =>
            {
                if (idx is not int hi || hi < 0 || hi >= rows.Count)
                {
                    lastIdx = null;
                    popup.IsOpen = false;
                    return;
                }
                if (lastIdx != hi)
                {
                    lastIdx = hi;
                    var row = rows[hi];
                    var xVal = (row.NumericX ?? hi).ToString("G", CultureInfo.InvariantCulture);
                    var yVal = CartesianCanvas.FormatCompactValue(row.Values.GetValueOrDefault(primarySeries), format);
                    tipContent.Children.Clear();
                    tipContent.Children.Add(new TextBlock
                    {
                        Text = primarySeries,
                        FontSize = 12,
                        FontWeight = FontWeight.Medium,
                        Foreground = OpenUITheme.Brush(theme.TextPrimary)
                    });
                    void AddMetric(string k, string v)
                    {
                        var itemPanel = new StackPanel { Spacing = 2 };
                        var hdr = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                        hdr.Children.Add(new Border
                        {
                            Width = 10,
                            Height = 10,
                            CornerRadius = new CornerRadius(2),
                            Background = OpenUITheme.Brush(dotColor),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        hdr.Children.Add(new TextBlock
                        {
                            Text = k,
                            FontSize = 12,
                            Foreground = OpenUITheme.Brush(theme.TextSecondary)
                        });
                        itemPanel.Children.Add(hdr);
                        itemPanel.Children.Add(new TextBlock
                        {
                            Text = v,
                            FontSize = 12,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = OpenUITheme.Brush(theme.TextPrimary),
                            Margin = new Thickness(16, 0, 0, 0)
                        });
                        tipContent.Children.Add(itemPanel);
                    }
                    AddMetric("X", xVal);
                    AddMetric("Y", yVal);
                    tipCard.Measure(new Size(320, 240));
                }

                var w = Math.Max(128, tipCard.DesiredSize.Width);
                var h = tipCard.DesiredSize.Height;
                var offX = pos.X + 14;
                var offY = pos.Y + 14;
                if (TopLevel.GetTopLevel(canvas) is { } top)
                {
                    var winPt = canvas.TranslatePoint(new Point(offX, offY), top);
                    if (winPt is { } wp)
                    {
                        if (wp.X + w > top.Bounds.Width - 8)
                            offX = pos.X - w - 14;
                        if (wp.Y + h > top.Bounds.Height - 8)
                            offY = pos.Y - h - 14;
                    }
                }
                popup.HorizontalOffset = offX;
                popup.VerticalOffset = offY;
                if (!popup.IsOpen) popup.IsOpen = true;
            };
            hitHost.PointerWheelChanged += (_, _) => popup.IsOpen = false;
            hitHost.DetachedFromVisualTree += (_, _) => popup.IsOpen = false;
        }

        root.Children.Add(hitHost);

        if (seriesKeys.Count > 1 || (chartType == "scatter" && seriesKeys.Count > 0))
        {
            var legend = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };
            for (var s = 0; s < seriesKeys.Count; s++)
            {
                var entry = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Margin = new Thickness(6, 2),
                    VerticalAlignment = VerticalAlignment.Center
                };
                entry.Children.Add(new Border
                {
                    Width = 10,
                    Height = 10,
                    CornerRadius = new CornerRadius(2),
                    Background = OpenUITheme.Brush(palette[s % palette.Count]),
                    VerticalAlignment = VerticalAlignment.Center
                });
                entry.Children.Add(new TextBlock
                {
                    Text = seriesKeys[s],
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(theme.TextPrimary),
                    VerticalAlignment = VerticalAlignment.Center
                });
                legend.Children.Add(entry);
            }
            root.Children.Add(legend);
        }

        return root;
    }

    private static Control BuildPieOrDonutLayout(
        bool isDonut,
        IReadOnlyList<IntelligentChartRow> rows,
        IReadOnlyList<string> seriesKeys,
        string format,
        OpenUITheme theme,
        bool animateEntrance)
    {
        var palette = theme.ChartPalette;
        var dataKey = seriesKeys.FirstOrDefault() ?? string.Empty;

        var slices = rows
            .Select(r => new PieSliceModel(
                r.Label,
                string.IsNullOrEmpty(dataKey) ? 0d : Math.Max(0, r.Values.GetValueOrDefault(dataKey))))
            .OrderByDescending(s => s.Value)
            .Select((s, i) => s with { Color = palette[i % palette.Count], Index = i })
            .ToList();

        var hiddenIndices = new HashSet<int>();
        var rowBorders = new List<Border>(slices.Count);
        var pctLabels = new List<TextBlock>(slices.Count);

        var pieCanvas = new PieCanvas(isDonut, slices, hiddenIndices, format, theme, animateEntrance)
        {
            Height = 230,
            MinWidth = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var hitHost = new Border
        {
            Background = Brushes.Transparent,
            Child = pieCanvas
        };

        void SyncLegendHighlight(int? hoveredIdx)
        {
            for (var i = 0; i < rowBorders.Count; i++)
            {
                var isHovered = hoveredIdx == i;
                var isDimmed = hoveredIdx is not null && !isHovered;
                var hlBg = Color.FromArgb(theme.IsDark ? (byte)20 : (byte)12, theme.TextPrimary.R, theme.TextPrimary.G, theme.TextPrimary.B);
                rowBorders[i].Background = isHovered ? new SolidColorBrush(hlBg) : Brushes.Transparent;
                rowBorders[i].Opacity = hiddenIndices.Contains(i) ? 0.35 : (isDimmed ? 0.55 : 1.0);
            }
        }

        void RefreshPercentages()
        {
            var visibleTotal = slices.Where(s => !hiddenIndices.Contains(s.Index)).Sum(s => s.Value);
            for (var i = 0; i < slices.Count; i++)
            {
                var s = slices[i];
                if (hiddenIndices.Contains(i))
                {
                    pctLabels[i].Text = "—";
                    continue;
                }
                if (string.Equals(format, "number", StringComparison.OrdinalIgnoreCase) && !isDonut)
                {
                    pctLabels[i].Text = s.Value.ToString("N0", CultureInfo.InvariantCulture);
                }
                else
                {
                    var pct = visibleTotal > 0 ? s.Value / visibleTotal * 100.0 : 0d;
                    pctLabels[i].Text = $"{pct.ToString("0.0", CultureInfo.InvariantCulture)}%";
                }
            }
        }

        pieCanvas.HoveredChanged += idx => SyncLegendHighlight(idx);

        hitHost.PointerMoved += (_, e) => pieCanvas.HandlePointerMoved(e.GetPosition(pieCanvas));
        hitHost.PointerExited += (_, _) => pieCanvas.ClearHover();

        var legendStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center
        };

        foreach (var slice in slices)
        {
            var swatch = new Border
            {
                Width = 10,
                Height = 10,
                CornerRadius = new CornerRadius(2),
                Background = OpenUITheme.Brush(slice.Color),
                VerticalAlignment = VerticalAlignment.Center
            };

            var nameTb = new TextBlock
            {
                Text = slice.Label,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(theme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var pctTb = new TextBlock
            {
                Text = string.Empty,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(theme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center
            };
            pctLabels.Add(pctTb);

            var left = new Grid();
            left.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            left.ColumnDefinitions.Add(new ColumnDefinition(8, GridUnitType.Pixel));
            left.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            Grid.SetColumn(swatch, 0);
            left.Children.Add(swatch);
            Grid.SetColumn(nameTb, 2);
            left.Children.Add(nameTb);

            var rowDock = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(pctTb, Dock.Right);
            pctTb.Margin = new Thickness(8, 0, 0, 0);
            rowDock.Children.Add(pctTb);
            rowDock.Children.Add(left);

            var rowBorder = new Border
            {
                CornerRadius = theme.RadiusSm,
                Padding = new Thickness(8, 5),
                Background = Brushes.Transparent,
                Cursor = OpenUIControlChrome.SafeHandCursor(),
                Child = rowDock
            };

            var capturedIdx = slice.Index;
            rowBorder.PointerEntered += (_, _) =>
            {
                if (!hiddenIndices.Contains(capturedIdx))
                {
                    pieCanvas.SetLegendHovered(capturedIdx);
                    SyncLegendHighlight(capturedIdx);
                }
            };
            rowBorder.PointerExited += (_, _) =>
            {
                pieCanvas.ClearHover();
                SyncLegendHighlight(null);
            };
            rowBorder.PointerPressed += (_, _) =>
            {
                if (!hiddenIndices.Remove(capturedIdx))
                {
                    if (hiddenIndices.Count + 1 < slices.Count)
                        hiddenIndices.Add(capturedIdx);
                }
                RefreshPercentages();
                pieCanvas.ClearHover();
                SyncLegendHighlight(null);
                pieCanvas.InvalidateVisual();
            };

            rowBorders.Add(rowBorder);
            legendStack.Children.Add(rowBorder);
        }

        RefreshPercentages();

        return new PieLayoutPanel(hitHost, pieCanvas, legendStack);
    }

    private sealed class PieLayoutPanel : Panel
    {
        private const double StackThreshold = 320.0;
        private const double SideGap = 8.0;
        private const double StackGap = 12.0;
        private readonly Control _pieHost;
        private readonly Control _pieCanvas;
        private readonly Control _legend;

        public PieLayoutPanel(Control pieHost, Control pieCanvas, Control legend)
        {
            _pieHost = pieHost;
            _pieCanvas = pieCanvas;
            _legend = legend;
            Children.Add(pieHost);
            Children.Add(legend);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var finiteW = !double.IsInfinity(availableSize.Width) && availableSize.Width > 0;
            var stacked = finiteW && availableSize.Width < StackThreshold;

            if (stacked)
            {
                var w = availableSize.Width;
                _pieCanvas.Height = Math.Clamp(w, 130.0, 210.0);
                _pieHost.Measure(new Size(w, double.PositiveInfinity));
                _legend.Measure(new Size(w, double.PositiveInfinity));
                return new Size(w, _pieHost.DesiredSize.Height + StackGap + _legend.DesiredSize.Height);
            }

            _pieCanvas.Height = 230.0;
            if (finiteW)
            {
                var colW = Math.Max(0, (availableSize.Width - SideGap) * 0.5);
                _pieHost.Measure(new Size(colW, availableSize.Height));
                _legend.Measure(new Size(colW, availableSize.Height));
                return new Size(availableSize.Width, Math.Max(_pieHost.DesiredSize.Height, _legend.DesiredSize.Height));
            }

            _pieHost.Measure(availableSize);
            _legend.Measure(availableSize);
            return new Size(
                _pieHost.DesiredSize.Width + SideGap + _legend.DesiredSize.Width,
                Math.Max(_pieHost.DesiredSize.Height, _legend.DesiredSize.Height));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var stacked = finalSize.Width < StackThreshold;
            if (stacked)
            {
                var pieH = _pieHost.DesiredSize.Height;
                var legH = _legend.DesiredSize.Height;
                _pieHost.Arrange(new Rect(0, 0, finalSize.Width, pieH));
                _legend.Arrange(new Rect(0, pieH + StackGap, finalSize.Width, legH));
                return new Size(finalSize.Width, Math.Max(finalSize.Height, pieH + StackGap + legH));
            }

            var colW = Math.Max(0, (finalSize.Width - SideGap) * 0.5);
            var h = Math.Max(finalSize.Height, Math.Max(_pieHost.DesiredSize.Height, _legend.DesiredSize.Height));
            _pieHost.Arrange(new Rect(0, 0, colW, h));
            _legend.Arrange(new Rect(colW + SideGap, 0, colW, h));
            return new Size(finalSize.Width, h);
        }
    }

    private sealed record PieSliceModel(string Label, double Value)
    {
        public Color Color { get; init; }
        public int Index { get; init; }
    }

    // ── Animated Pie / Donut Canvas ────────────────────────────────────────────
    private sealed class PieCanvas : Control
    {
        private readonly bool _isDonut;
        private readonly List<PieSliceModel> _allSlices;
        private readonly HashSet<int> _hidden;
        private readonly string _format;
        private readonly OpenUITheme _theme;
        private readonly DispatcherTimer _animTimer;

        private readonly double[] _slicePopProgress;
        private readonly double[] _sliceOpacity;
        private double _entranceProgress;
        private int? _hoveredIndex;
        private Point _pointerPos;
        private bool _pointerInsideCanvas;

        public event Action<int?>? HoveredChanged;

        public PieCanvas(
            bool isDonut,
            List<PieSliceModel> slices,
            HashSet<int> hidden,
            string format,
            OpenUITheme theme,
            bool animateEntrance)
        {
            _isDonut = isDonut;
            _allSlices = slices;
            _hidden = hidden;
            _format = format;
            _theme = theme;
            _entranceProgress = animateEntrance ? 0.0 : 1.0;

            _slicePopProgress = new double[slices.Count];
            _sliceOpacity = Enumerable.Repeat(1.0, slices.Count).ToArray();

            _animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _animTimer.Tick += (_, _) => StepAnimations();

            AttachedToVisualTree += (_, _) =>
            {
                if (_entranceProgress < 0.999) _animTimer.Start();
            };
            DetachedFromVisualTree += (_, _) => _animTimer.Stop();
        }

        private void StepAnimations()
        {
            var dirty = false;

            if (_entranceProgress < 0.999)
            {
                _entranceProgress = Math.Min(1.0, _entranceProgress + 0.075);
                dirty = true;
            }

            for (var i = 0; i < _allSlices.Count; i++)
            {
                var targetPop = _hoveredIndex == i ? 1.0 : 0.0;
                var targetOp = _hoveredIndex is null ? 1.0 : (_hoveredIndex == i ? 1.0 : 0.35);

                if (Math.Abs(_slicePopProgress[i] - targetPop) > 0.004)
                {
                    _slicePopProgress[i] += (targetPop - _slicePopProgress[i]) * 0.24;
                    dirty = true;
                }
                else if (Math.Abs(_slicePopProgress[i] - targetPop) > 0)
                {
                    _slicePopProgress[i] = targetPop;
                    dirty = true;
                }

                if (Math.Abs(_sliceOpacity[i] - targetOp) > 0.004)
                {
                    _sliceOpacity[i] += (targetOp - _sliceOpacity[i]) * 0.22;
                    dirty = true;
                }
                else if (Math.Abs(_sliceOpacity[i] - targetOp) > 0)
                {
                    _sliceOpacity[i] = targetOp;
                    dirty = true;
                }
            }

            if (dirty) InvalidateVisual();
            else _animTimer.Stop();
        }

        public void SetLegendHovered(int idx)
        {
            _pointerInsideCanvas = false;
            if (_hoveredIndex != idx)
            {
                _hoveredIndex = idx;
                _animTimer.Start();
                InvalidateVisual();
            }
        }

        public void ClearHover()
        {
            _pointerInsideCanvas = false;
            if (_hoveredIndex is not null)
            {
                _hoveredIndex = null;
                HoveredChanged?.Invoke(null);
                _animTimer.Start();
                InvalidateVisual();
            }
        }

        public void HandlePointerMoved(Point pos)
        {
            _pointerPos = pos;
            _pointerInsideCanvas = true;

            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 20 || h <= 20) return;

            var cx = w / 2.0;
            var cy = h / 2.0;
            var outerR = Math.Max(32, Math.Min(w, h) * 0.43);
            var holeR = _isDonut ? outerR * 0.90 * 0.28 : 0d;

            var dx = pos.X - cx;
            var dy = pos.Y - cy;
            var dist = Math.Sqrt(dx * dx + dy * dy);

            int? hit = null;
            if (dist >= holeR && dist <= outerR + 12)
            {
                var angle = Math.Atan2(dy, dx) + Math.PI / 2.0;
                if (angle < 0) angle += Math.PI * 2.0;

                var visible = _allSlices.Where(s => !_hidden.Contains(s.Index) && s.Value > 0).ToList();
                var total = visible.Sum(s => s.Value);
                if (total > 0)
                {
                    var cur = 0d;
                    foreach (var s in visible)
                    {
                        var sweep = s.Value / total * Math.PI * 2.0;
                        if (angle >= cur && angle <= cur + sweep)
                        {
                            hit = s.Index;
                            break;
                        }
                        cur += sweep;
                    }
                }
            }

            if (hit != _hoveredIndex)
            {
                _hoveredIndex = hit;
                HoveredChanged?.Invoke(hit);
                _animTimer.Start();
                InvalidateVisual();
            }
            else if (hit is not null)
            {
                InvalidateVisual();
            }
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var w = Bounds.Width;
            var h = Bounds.Height;
            var visible = _allSlices.Where(s => !_hidden.Contains(s.Index) && s.Value > 0).ToList();
            var total = visible.Sum(s => s.Value);
            if (w <= 20 || h <= 20 || total <= 0)
            {
                var ft = MakeText("No chart data", 12, _theme.TextMuted);
                context.DrawText(ft, new Point((w - ft.Width) / 2, (h - ft.Height) / 2));
                return;
            }

            var ease = EaseOutCubic(_entranceProgress);
            var cx = w / 2.0;
            var cy = h / 2.0;
            var baseOuterR = Math.Max(32, Math.Min(w, h) * 0.43);
            var outerR = baseOuterR * (0.86 + 0.14 * ease);
            var bandInnerR = _isDonut ? outerR * 0.90 : 0d;
            var holeR = _isDonut ? bandInnerR * 0.28 : 0d;

            var padAngleRad = visible.Count > 1 && _isDonut ? 0.5 * Math.PI / 180.0 : 0d;
            var startRad = -Math.PI / 2.0;
            var sunkColor = Color.FromArgb(_theme.IsDark ? (byte)16 : (byte)11, _theme.TextPrimary.R, _theme.TextPrimary.G, _theme.TextPrimary.B);
            PieSliceModel? hoveredSlice = null;
            Point hoveredMidPoint = default;

            using var entranceOp = ease < 0.999 ? context.PushOpacity(ease) : (DrawingContext.PushedState?)null;

            foreach (var slice in visible)
            {
                var fullSweep = slice.Value / total * Math.PI * 2.0 * (0.15 + 0.85 * ease);
                var effectivePad = Math.Min(padAngleRad, fullSweep * 0.25);
                var a0 = startRad + effectivePad / 2.0;
                var a1 = startRad + fullSweep - effectivePad / 2.0;
                var mid = (startRad + startRad + fullSweep) / 2.0;
                startRad += fullSweep;

                if (a1 <= a0) continue;

                var pop = visible.Count > 1 ? _slicePopProgress[slice.Index] * 8.0 : 0.0;
                var scx = cx + Math.Cos(mid) * pop;
                var scy = cy + Math.Sin(mid) * pop;

                if (_hoveredIndex == slice.Index)
                {
                    hoveredSlice = slice;
                    var anchorR = (outerR + holeR) * 0.55;
                    hoveredMidPoint = new Point(scx + Math.Cos(mid) * anchorR, scy + Math.Sin(mid) * anchorR);
                }

                var op = _sliceOpacity[slice.Index];
                using var opScope = op < 0.999 ? context.PushOpacity(op) : (DrawingContext.PushedState?)null;

                if (_isDonut)
                {
                    var trackGeo = BuildAnnularSector(scx, scy, bandInnerR, holeR, a0, a1);
                    context.DrawGeometry(new SolidColorBrush(sunkColor), null, trackGeo);

                    var bandGeo = BuildAnnularSector(scx, scy, outerR, bandInnerR, a0, a1);
                    context.DrawGeometry(new SolidColorBrush(slice.Color), null, bandGeo);
                }
                else
                {
                    var sliceBrush = new SolidColorBrush(slice.Color);
                    var pieGeo = BuildAnnularSector(scx, scy, outerR, 0, a0, a1);
                    context.DrawGeometry(sliceBrush, new Pen(sliceBrush, 0.5), pieGeo);
                }
            }

            if (hoveredSlice is not null)
            {
                var anchor = _pointerInsideCanvas ? _pointerPos : hoveredMidPoint;
                DrawSliceTooltip(context, w, h, hoveredSlice, total, anchor);
            }
        }

        private void DrawSliceTooltip(DrawingContext context, double w, double h, PieSliceModel slice, double total, Point anchor)
        {
            var valText = string.Equals(_format, "percent", StringComparison.OrdinalIgnoreCase)
                ? $"{(total > 0 ? slice.Value / total * 100 : 0):0.0}%"
                : slice.Value.ToString("N0", CultureInfo.InvariantCulture);
            DrawTooltipCard(
                context,
                _theme,
                w,
                h,
                slice.Label,
                [(slice.Color, slice.Label, valText)],
                anchor,
                twoItemsVertical: false);
        }
    }

    // ── Animated Cartesian Canvas (Bar, Line, Area, Scatter) ───────────────────
    private sealed class CartesianCanvas : Control
    {
        private readonly string _chartType;
        private readonly IReadOnlyList<IntelligentChartRow> _rows;
        private readonly IReadOnlyList<string> _seriesKeys;
        private readonly string _format;
        private readonly bool _stacked;
        private readonly OpenUITheme _theme;
        private readonly DispatcherTimer _animTimer;

        private double _entranceProgress;
        private int? _hoveredIndex;
        private double _animatedHoverX = double.NaN;
        private double _hoverAlpha;
        private Point _pointerPos;
        private Point? _animatedTooltipAnchor;
        private Rect _lastPlot;

        public CartesianCanvas(
            string chartType,
            IReadOnlyList<IntelligentChartRow> rows,
            IReadOnlyList<string> seriesKeys,
            string format,
            bool stacked,
            OpenUITheme theme,
            bool animateEntrance)
        {
            _chartType = chartType;
            _rows = rows;
            _seriesKeys = seriesKeys;
            _format = format;
            _stacked = stacked;
            _theme = theme;
            _entranceProgress = animateEntrance ? 0.0 : 1.0;

            _animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _animTimer.Tick += (_, _) => StepAnimations();

            AttachedToVisualTree += (_, _) =>
            {
                if (_entranceProgress < 0.999) _animTimer.Start();
            };
            DetachedFromVisualTree += (_, _) => _animTimer.Stop();
        }

        private void StepAnimations()
        {
            var dirty = false;

            if (_entranceProgress < 0.999)
            {
                _entranceProgress = Math.Min(1.0, _entranceProgress + 0.065);
                dirty = true;
            }

            var targetAlpha = _hoveredIndex is not null ? 1.0 : 0.0;
            if (Math.Abs(_hoverAlpha - targetAlpha) > 0.01)
            {
                _hoverAlpha += (targetAlpha - _hoverAlpha) * 0.25;
                dirty = true;
            }
            else if (Math.Abs(_hoverAlpha - targetAlpha) > 0)
            {
                _hoverAlpha = targetAlpha;
                dirty = true;
            }

            if (_hoveredIndex is int hi && _lastPlot.Width > 0)
            {
                var targetX = GetAnchorX(hi, _lastPlot);
                if (double.IsNaN(_animatedHoverX))
                {
                    _animatedHoverX = targetX;
                    dirty = true;
                }
                else if (Math.Abs(_animatedHoverX - targetX) > 0.4)
                {
                    _animatedHoverX += (targetX - _animatedHoverX) * 0.28;
                    dirty = true;
                }
                else if (Math.Abs(_animatedHoverX - targetX) > 0)
                {
                    _animatedHoverX = targetX;
                    dirty = true;
                }

                // Soft-follow tooltip toward live mouse pointer (matching ChartTooltip's springPresets.tooltip)
                if (_animatedTooltipAnchor is not { } curTip)
                {
                    _animatedTooltipAnchor = _pointerPos;
                    dirty = true;
                }
                else
                {
                    var dx = _pointerPos.X - curTip.X;
                    var dy = _pointerPos.Y - curTip.Y;
                    if (Math.Abs(dx) > 0.5 || Math.Abs(dy) > 0.5)
                    {
                        _animatedTooltipAnchor = new Point(curTip.X + dx * 0.28, curTip.Y + dy * 0.28);
                        dirty = true;
                    }
                    else if (dx != 0 || dy != 0)
                    {
                        _animatedTooltipAnchor = _pointerPos;
                        dirty = true;
                    }
                }
            }
            else if (_hoverAlpha <= 0.01)
            {
                _animatedHoverX = double.NaN;
                _animatedTooltipAnchor = null;
            }

            if (dirty) InvalidateVisual();
            else _animTimer.Stop();
        }

        private double GetAnchorX(int idx, Rect plot)
        {
            if (_chartType is "line" or "area")
            {
                return _rows.Count == 1
                    ? plot.Left + plot.Width / 2
                    : plot.Left + plot.Width * idx / (_rows.Count - 1);
            }
            if (_chartType == "scatter")
            {
                var xs = _rows.Select((r, i) => r.NumericX ?? i).ToList();
                var minX = xs.Min();
                var maxX = xs.Max();
                if (Math.Abs(maxX - minX) < 1e-9) { minX -= 1; maxX += 1; }
                return plot.Left + (xs[idx] - minX) / (maxX - minX) * plot.Width;
            }
            var bandSlot = plot.Width / _rows.Count;
            return plot.Left + (idx + 0.5) * bandSlot;
        }

        public event Action<int?, Point>? ScatterHoverChanged;

        public void HandlePointerMoved(Point pos)
        {
            if (_rows.Count == 0 || _lastPlot.Width <= 0) return;
            _pointerPos = pos;

            int? nextHover = null;
            if (pos.X >= _lastPlot.Left - 12 && pos.X <= _lastPlot.Right + 12 &&
                pos.Y >= 0 && pos.Y <= Bounds.Height)
            {
                if (_chartType is "line" or "area" or "scatter" && _rows.Count > 1)
                {
                    if (_chartType == "scatter")
                    {
                        var xs = _rows.Select((r, i) => r.NumericX ?? i).ToList();
                        var minX = xs.Min();
                        var maxX = xs.Max();
                        if (Math.Abs(maxX - minX) < 1e-9) { minX -= 1; maxX += 1; }
                        var minY = Math.Min(0d, _rows.Min(r => _seriesKeys.Min(k => r.Values.GetValueOrDefault(k))));
                        var maxY = Math.Max(0d, _rows.Max(r => _seriesKeys.Max(k => r.Values.GetValueOrDefault(k))));
                        var (niceMinY, niceMaxY, _) = ComputeNiceTicks(minY, maxY, desiredCount: 5);
                        var bestDist = double.MaxValue;
                        for (var i = 0; i < _rows.Count; i++)
                        {
                            var px = _lastPlot.Left + (xs[i] - minX) / (maxX - minX) * _lastPlot.Width;
                            foreach (var k in _seriesKeys)
                            {
                                var py = _lastPlot.Bottom - (_rows[i].Values.GetValueOrDefault(k) - niceMinY) / (niceMaxY - niceMinY) * _lastPlot.Height;
                                var dx = pos.X - px;
                                var dy = pos.Y - py;
                                var d = dx * dx + dy * dy;
                                if (d < bestDist) { bestDist = d; nextHover = i; }
                            }
                        }
                    }
                    else
                    {
                        var idx = (int)Math.Round((pos.X - _lastPlot.Left) / _lastPlot.Width * (_rows.Count - 1));
                        nextHover = Math.Clamp(idx, 0, _rows.Count - 1);
                    }
                }
                else
                {
                    var idx = (int)Math.Floor((pos.X - _lastPlot.Left) / (_lastPlot.Width / _rows.Count));
                    nextHover = Math.Clamp(idx, 0, _rows.Count - 1);
                }
            }

            if (nextHover != _hoveredIndex)
            {
                _hoveredIndex = nextHover;
                if (nextHover is int hi && double.IsNaN(_animatedHoverX))
                    _animatedHoverX = GetAnchorX(hi, _lastPlot);
                if (nextHover is not null && _animatedTooltipAnchor is null)
                    _animatedTooltipAnchor = pos;
                _animTimer.Start();
                InvalidateVisual();
            }
            else if (nextHover is not null)
            {
                _animTimer.Start();
                InvalidateVisual();
            }

            if (_chartType == "scatter")
                ScatterHoverChanged?.Invoke(_hoveredIndex, pos);
        }

        public void ClearHover()
        {
            if (_chartType == "scatter")
                ScatterHoverChanged?.Invoke(null, default);
            if (_hoveredIndex is not null)
            {
                _hoveredIndex = null;
                _animTimer.Start();
                InvalidateVisual();
            }
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 20 || h <= 20 || _rows.Count == 0 || _seriesKeys.Count == 0)
            {
                var ft = MakeText("No chart data", 12, _theme.TextMuted);
                context.DrawText(ft, new Point((w - ft.Width) / 2, (h - ft.Height) / 2));
                return;
            }

            switch (_chartType)
            {
                case "line":
                    RenderLineOrArea(context, w, h, fillArea: false);
                    break;
                case "area":
                    RenderLineOrArea(context, w, h, fillArea: true);
                    break;
                case "scatter":
                    RenderScatter(context, w, h);
                    break;
                default:
                    RenderBar(context, w, h);
                    break;
            }
        }

        private (Rect Plot, double MinY, double MaxY, List<double> Ticks) ComputeCartesianBounds(double w, double h, bool allowStackedSum)
        {
            double minVal = 0;
            double maxVal = 0;

            if (allowStackedSum && _stacked)
            {
                foreach (var row in _rows)
                {
                    var posSum = 0d;
                    var negSum = 0d;
                    foreach (var key in _seriesKeys)
                    {
                        var v = row.Values.GetValueOrDefault(key);
                        if (v >= 0) posSum += v;
                        else negSum += v;
                    }
                    maxVal = Math.Max(maxVal, posSum);
                    minVal = Math.Min(minVal, negSum);
                }
            }
            else
            {
                foreach (var row in _rows)
                {
                    foreach (var key in _seriesKeys)
                    {
                        var v = row.Values.GetValueOrDefault(key);
                        maxVal = Math.Max(maxVal, v);
                        minVal = Math.Min(minVal, v);
                    }
                }
            }

            var (niceMin, niceMax, ticks) = ComputeNiceTicks(minVal, maxVal, desiredCount: 5);

            var maxLabelW = ticks.Max(tk => MakeText(FormatValue(tk), 11, _theme.TextSecondary).Width);
            var padLeft = Math.Max(34, maxLabelW + 12);
            const double padRight = 14;
            const double padTopPx = 10;
            const double padBottomPx = 26;

            var plot = new Rect(
                padLeft,
                padTopPx,
                Math.Max(20, w - padLeft - padRight),
                Math.Max(20, h - padTopPx - padBottomPx));
            _lastPlot = plot;
            return (plot, niceMin, niceMax, ticks);
        }

        private static (double Min, double Max, List<double> Ticks) ComputeNiceTicks(double minVal, double maxVal, int desiredCount, bool zeroBaseline = true)
        {
            if (Math.Abs(maxVal - minVal) < 1e-9)
                maxVal = minVal + 1;

            var rawRange = maxVal - minVal;
            var roughStep = rawRange / Math.Max(2, desiredCount - 1);
            var mag = Math.Pow(10, Math.Floor(Math.Log10(roughStep)));
            var norm = roughStep / mag;
            var niceNorm = norm <= 1.2 ? 1 : norm <= 2.5 ? 2 : norm <= 5 ? 5 : 10;
            var step = niceNorm * mag;

            var niceMin = zeroBaseline
                ? (minVal < 0 ? Math.Floor(minVal / step) * step : 0d)
                : Math.Floor(minVal / step) * step;
            var niceMax = Math.Ceiling(maxVal / step) * step;
            if (niceMax <= niceMin) niceMax = niceMin + step;

            var ticks = new List<double>();
            for (var i = 0; i < 64; i++)
            {
                var v = niceMin + i * step;
                if (v > niceMax + step * 0.001) break;
                ticks.Add(Math.Round(v, 8));
            }

            return (niceMin, niceMax, ticks);
        }

        private void DrawGridAndYAxis(DrawingContext context, Rect plot, double minY, double maxY, IReadOnlyList<double> ticks)
        {
            var gridColor = Color.FromArgb(_theme.IsDark ? (byte)22 : (byte)16, _theme.TextPrimary.R, _theme.TextPrimary.G, _theme.TextPrimary.B);
            var dashedPen = new Pen(new SolidColorBrush(gridColor), 1, new DashStyle([3, 3], 0));
            var solidZeroPen = new Pen(new SolidColorBrush(gridColor), 1);

            foreach (var tick in ticks)
            {
                var t = (tick - minY) / (maxY - minY);
                var y = plot.Bottom - plot.Height * t;
                var pen = minY < 0 && Math.Abs(tick) < 1e-9 ? solidZeroPen : dashedPen;
                context.DrawLine(pen, new Point(plot.Left, y), new Point(plot.Right, y));

                var label = MakeText(FormatValue(tick), 11, _theme.TextSecondary);
                context.DrawText(label, new Point(Math.Max(0, plot.Left - label.Width - 10), y - label.Height / 2));
            }
        }

        private void DrawXLabels(DrawingContext context, Rect plot, bool pointAligned)
        {
            var n = _rows.Count;
            var maxLabels = Math.Max(2, (int)(plot.Width / 56));
            var step = Math.Max(1, (int)Math.Ceiling((double)n / maxLabels));

            for (var i = 0; i < n; i += step)
            {
                var cx = pointAligned
                    ? (n == 1 ? plot.Left + plot.Width / 2 : plot.Left + plot.Width * i / (n - 1))
                    : (plot.Left + plot.Width * (i + 0.5) / n);
                var raw = _rows[i].Label;
                if (raw.Length > 12) raw = raw[..11] + "…";
                var ft = MakeText(raw, 11, _theme.TextSecondary);
                var x = Math.Clamp(cx - ft.Width / 2, plot.Left, Math.Max(plot.Left, plot.Right - ft.Width));
                context.DrawText(ft, new Point(x, plot.Bottom + 8));
            }
        }

        private void RenderBar(DrawingContext context, double w, double h)
        {
            var (plot, minY, maxY, ticks) = ComputeCartesianBounds(w, h, allowStackedSum: true);
            DrawGridAndYAxis(context, plot, minY, maxY, ticks);

            var ease = EaseOutCubic(_entranceProgress);
            double ToY(double v) => plot.Bottom - (v * ease - minY) / (maxY - minY) * plot.Height;
            var zeroY = plot.Bottom - (0 - minY) / (maxY - minY) * plot.Height;
            var bandSlot = plot.Width / _rows.Count;

            // Gliding hover column highlight matching BarChart Crosshair
            if (_hoverAlpha > 0.01 && !double.IsNaN(_animatedHoverX))
            {
                var hlWidth = bandSlot * 0.90;
                var hlRect = new Rect(_animatedHoverX - hlWidth / 2, plot.Top, hlWidth, plot.Height);
                var hlAlpha = (byte)Math.Round(12 * _hoverAlpha);
                var hlColor = Color.FromArgb(hlAlpha, _theme.TextPrimary.R, _theme.TextPrimary.G, _theme.TextPrimary.B);
                context.DrawRectangle(new SolidColorBrush(hlColor), null, hlRect, 4, 4);
            }

            const double maxBarWidth = 16;
            const double barRadius = 4;

            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var bandLeft = plot.Left + i * bandSlot;

                if (_stacked)
                {
                    var barW = Math.Clamp(bandSlot * 0.6, 6, maxBarWidth);
                    var x = bandLeft + (bandSlot - barW) / 2;

                    var posBase = 0d;
                    var negBase = 0d;
                    var lastPosIdx = -1;
                    var lastNegIdx = -1;
                    for (var s = 0; s < _seriesKeys.Count; s++)
                    {
                        var val = row.Values.GetValueOrDefault(_seriesKeys[s]);
                        if (val > 0) lastPosIdx = s;
                        else if (val < 0) lastNegIdx = s;
                    }

                    for (var s = 0; s < _seriesKeys.Count; s++)
                    {
                        var val = row.Values.GetValueOrDefault(_seriesKeys[s]);
                        if (Math.Abs(val) < 1e-12) continue;
                        var brush = OpenUITheme.Brush(_theme.ChartPalette[s % _theme.ChartPalette.Count]);
                        double yTop, yBot;
                        bool roundTop = false, roundBottom = false;
                        if (val >= 0)
                        {
                            yBot = ToY(posBase);
                            posBase += val;
                            yTop = ToY(posBase);
                            roundTop = s == lastPosIdx;
                        }
                        else
                        {
                            yTop = ToY(negBase);
                            negBase += val;
                            yBot = ToY(negBase);
                            roundBottom = s == lastNegIdx;
                        }
                        var rect = new Rect(x, Math.Min(yTop, yBot), barW, Math.Max(1, Math.Abs(yBot - yTop)));
                        DrawDirectionalRoundedRect(context, brush, rect, roundTop ? barRadius : 0, roundBottom ? barRadius : 0);
                    }
                }
                else
                {
                    var innerBand = bandSlot * 0.72;
                    var perSeriesSlot = innerBand / _seriesKeys.Count;
                    var barW = Math.Clamp(perSeriesSlot * 0.82, 6, maxBarWidth);
                    var barGap = Math.Min(10, Math.Max(4, perSeriesSlot - barW));
                    var totalGroupW = _seriesKeys.Count * barW + (_seriesKeys.Count - 1) * barGap;
                    var startX = bandLeft + (bandSlot - totalGroupW) / 2;

                    for (var s = 0; s < _seriesKeys.Count; s++)
                    {
                        var val = row.Values.GetValueOrDefault(_seriesKeys[s]);
                        var brush = OpenUITheme.Brush(_theme.ChartPalette[s % _theme.ChartPalette.Count]);
                        var yVal = ToY(val);
                        var x = startX + s * (barW + barGap);
                        var rect = new Rect(x, Math.Min(yVal, zeroY), barW, Math.Max(1, Math.Abs(zeroY - yVal)));
                        DrawDirectionalRoundedRect(context, brush, rect, val >= 0 ? barRadius : 0, val < 0 ? barRadius : 0);
                    }
                }
            }

            DrawXLabels(context, plot, pointAligned: false);
            DrawHoverTooltip(context, plot);
        }

        private void RenderLineOrArea(DrawingContext context, double w, double h, bool fillArea)
        {
            var (plot, minY, maxY, ticks) = ComputeCartesianBounds(w, h, allowStackedSum: fillArea && _stacked);
            DrawGridAndYAxis(context, plot, minY, maxY, ticks);

            var ease = EaseOutCubic(_entranceProgress);
            double ToX(int idx) => _rows.Count == 1
                ? plot.Left + plot.Width / 2
                : plot.Left + plot.Width * idx / (_rows.Count - 1);
            double ToY(double v) => plot.Bottom - (v - minY) / (maxY - minY) * plot.Height;
            var zeroY = ToY(0);

            var splines = new List<MonotoneSpline>(_seriesKeys.Count);
            var runningTotals = new double[_rows.Count];

            for (var s = 0; s < _seriesKeys.Count; s++)
            {
                var key = _seriesKeys[s];
                var pts = new List<Point>(_rows.Count);
                var basePts = new List<Point>(_rows.Count);
                for (var i = 0; i < _rows.Count; i++)
                {
                    var val = _rows[i].Values.GetValueOrDefault(key);
                    if (fillArea && _stacked)
                    {
                        var y0 = ToY(runningTotals[i]);
                        runningTotals[i] += val;
                        var y1 = ToY(runningTotals[i]);
                        pts.Add(new Point(ToX(i), y1));
                        basePts.Add(new Point(ToX(i), y0));
                    }
                    else
                    {
                        pts.Add(new Point(ToX(i), ToY(val)));
                        basePts.Add(new Point(ToX(i), zeroY));
                    }
                }
                splines.Add(new MonotoneSpline(pts, basePts));
            }

            // Clip reveal horizontally during entrance animation (left -> right sweep matching SVG clipRect reveal)
            var clipRect = ease < 0.999
                ? new Rect(plot.Left - 4, plot.Top - 6, (plot.Width + 8) * ease, plot.Height + 12)
                : (Rect?)null;

            using (clipRect.HasValue ? context.PushClip(clipRect.Value) : (DrawingContext.PushedState?)null)
            {
                // Draw in reverse order or normal order with translucent vertical gradient (`0.60 -> 0.0`)
                for (var s = 0; s < _seriesKeys.Count; s++)
                {
                    var color = _theme.ChartPalette[s % _theme.ChartPalette.Count];
                    var spline = splines[s];
                    if (spline.Count == 0) continue;

                    if (fillArea && spline.Count >= 2)
                    {
                        var areaGeo = spline.BuildAreaGeometry();
                        var topY = spline.Points.Min(p => p.Y);
                        var botY = spline.BasePoints.Max(p => p.Y);
                        if (Math.Abs(botY - topY) < 1) botY = topY + 1;

                        // Official GradientDefs: 5% -> 0.60 opacity, 95% -> 0.0 opacity
                        var grad = new LinearGradientBrush
                        {
                            StartPoint = new RelativePoint(new Point(0, topY), RelativeUnit.Absolute),
                            EndPoint = new RelativePoint(new Point(0, botY), RelativeUnit.Absolute),
                            GradientStops =
                            {
                                new GradientStop(Color.FromArgb(153, color.R, color.G, color.B), 0.05),
                                new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 0.95)
                            }
                        };
                        context.DrawGeometry(grad, null, areaGeo);
                    }

                    var lineGeo = spline.BuildLineGeometry();
                    if (lineGeo is not null)
                    {
                        context.DrawGeometry(
                            null,
                            new Pen(new SolidColorBrush(color), 2.0, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round),
                            lineGeo);
                    }
                }
            }

            // Official LineChart & AreaChart default to `crosshair = false`, `highlight = false`,
            // `activeDots = true`: no vertical crosshair or thickened curve, only gliding active dots on the spline.
            if (_hoverAlpha > 0.01 && !double.IsNaN(_animatedHoverX))
            {
                using var hoverOp = _hoverAlpha < 0.999 ? context.PushOpacity(_hoverAlpha) : (DrawingContext.PushedState?)null;

                var cx = Math.Clamp(_animatedHoverX, plot.Left, plot.Right);
                var outerFill = OpenUITheme.Brush(_theme.Surface);
                var outerStroke = new Pen(new SolidColorBrush(Color.FromArgb(24, _theme.TextPrimary.R, _theme.TextPrimary.G, _theme.TextPrimary.B)), 1);
                for (var s = 0; s < _seriesKeys.Count; s++)
                {
                    var color = _theme.ChartPalette[s % _theme.ChartPalette.Count];
                    var cy = splines[s].EvaluateY(cx);
                    var center = new Point(cx, cy);
                    context.DrawEllipse(outerFill, outerStroke, center, 4.0, 4.0);
                    context.DrawEllipse(new SolidColorBrush(color), null, center, 2.0, 2.0);
                }
            }

            DrawXLabels(context, plot, pointAligned: true);
            DrawHoverTooltip(context, plot);
        }

        private void RenderScatter(DrawingContext context, double w, double h)
        {
            var (plot, minY, maxY, ticks) = ComputeCartesianBounds(w, h, allowStackedSum: false);
            DrawGridAndYAxis(context, plot, minY, maxY, ticks);

            var ease = EaseOutCubic(_entranceProgress);
            var xs = _rows.Select((r, i) => r.NumericX ?? i).ToList();
            var minX = xs.Min();
            var maxX = xs.Max();
            if (Math.Abs(maxX - minX) < 1e-9) { minX -= 1; maxX += 1; }

            var (_, _, xTicks) = ComputeNiceTicks(minX, maxX, Math.Max(3, (int)(plot.Width / 56)), zeroBaseline: false);
            var gridColor = Color.FromArgb(_theme.IsDark ? (byte)22 : (byte)16, _theme.TextPrimary.R, _theme.TextPrimary.G, _theme.TextPrimary.B);
            var dashedPen = new Pen(new SolidColorBrush(gridColor), 1, new DashStyle([3, 3], 0));

            double ToX(double v) => plot.Left + (v - minX) / (maxX - minX) * plot.Width;
            double ToY(double v) => plot.Bottom - (v - minY) / (maxY - minY) * plot.Height;

            foreach (var xt in xTicks)
            {
                if (xt < minX - 1e-9 || xt > maxX + 1e-9) continue;
                var px = ToX(xt);
                context.DrawLine(dashedPen, new Point(px, plot.Top), new Point(px, plot.Bottom));
                var ft = MakeText(xt.ToString("G", CultureInfo.InvariantCulture), 11, _theme.TextSecondary);
                var lx = Math.Clamp(px - ft.Width / 2, plot.Left, Math.Max(plot.Left, plot.Right - ft.Width));
                context.DrawText(ft, new Point(lx, plot.Bottom + 8));
            }

            var haloStroke = new Pen(OpenUITheme.Brush(_theme.Surface), 1.5);
            for (var s = 0; s < _seriesKeys.Count; s++)
            {
                var key = _seriesKeys[s];
                var color = _theme.ChartPalette[s % _theme.ChartPalette.Count];
                var fill = new SolidColorBrush(color);

                for (var i = 0; i < _rows.Count; i++)
                {
                    var pt = new Point(ToX(xs[i]), ToY(_rows[i].Values.GetValueOrDefault(key)));
                    var r = (_hoveredIndex == i ? 5.25 : 3.5) * ease;
                    if (r > 0.2) context.DrawEllipse(fill, haloStroke, pt, r, r);
                }
            }

            DrawHoverTooltip(context, plot);
        }

        private void DrawHoverTooltip(DrawingContext context, Rect plot)
        {
            if (_chartType == "scatter") return;
            if (_hoveredIndex is not int idx || idx < 0 || idx >= _rows.Count || _hoverAlpha <= 0.02) return;

            using var op = _hoverAlpha < 0.999 ? context.PushOpacity(_hoverAlpha) : (DrawingContext.PushedState?)null;
            var row = _rows[idx];
            var anchor = _animatedTooltipAnchor ?? _pointerPos;

            if (_chartType == "scatter" && _seriesKeys.Count > 0)
            {
                var primarySeries = _seriesKeys[0];
                var color = _theme.ChartPalette[0];
                var xVal = (row.NumericX ?? idx).ToString("G", CultureInfo.InvariantCulture);
                var yVal = FormatValue(row.Values.GetValueOrDefault(primarySeries));
                DrawTooltipCard(
                    context,
                    _theme,
                    Bounds.Width,
                    Bounds.Height,
                    primarySeries,
                    [(color, "X", xVal), (color, "Y", yVal)],
                    anchor,
                    twoItemsVertical: true,
                    placeBelow: true);
                return;
            }

            var items = new List<(Color Color, string Key, string Value)>(_seriesKeys.Count);
            for (var s = 0; s < _seriesKeys.Count; s++)
            {
                var k = _seriesKeys[s];
                items.Add((_theme.ChartPalette[s % _theme.ChartPalette.Count], k, FormatValue(row.Values.GetValueOrDefault(k))));
            }
            DrawTooltipCard(
                context,
                _theme,
                Bounds.Width,
                Bounds.Height,
                row.Label,
                items,
                anchor,
                twoItemsVertical: false);
        }

        private static void DrawDirectionalRoundedRect(DrawingContext context, IBrush brush, Rect rect, double topRadius, double bottomRadius)
        {
            topRadius = Math.Min(topRadius, Math.Min(rect.Width / 2, rect.Height));
            bottomRadius = Math.Min(bottomRadius, Math.Min(rect.Width / 2, rect.Height));

            if (topRadius <= 0.1 && bottomRadius <= 0.1)
            {
                context.DrawRectangle(brush, null, rect);
                return;
            }

            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                g.BeginFigure(new Point(rect.Left + topRadius, rect.Top), isFilled: true);
                g.LineTo(new Point(rect.Right - topRadius, rect.Top));
                if (topRadius > 0.1)
                    g.ArcTo(new Point(rect.Right, rect.Top + topRadius), new Size(topRadius, topRadius), 0, false, SweepDirection.Clockwise);
                g.LineTo(new Point(rect.Right, rect.Bottom - bottomRadius));
                if (bottomRadius > 0.1)
                    g.ArcTo(new Point(rect.Right - bottomRadius, rect.Bottom), new Size(bottomRadius, bottomRadius), 0, false, SweepDirection.Clockwise);
                g.LineTo(new Point(rect.Left + bottomRadius, rect.Bottom));
                if (bottomRadius > 0.1)
                    g.ArcTo(new Point(rect.Left, rect.Bottom - bottomRadius), new Size(bottomRadius, bottomRadius), 0, false, SweepDirection.Clockwise);
                g.LineTo(new Point(rect.Left, rect.Top + topRadius));
                if (topRadius > 0.1)
                    g.ArcTo(new Point(rect.Left + topRadius, rect.Top), new Size(topRadius, topRadius), 0, false, SweepDirection.Clockwise);
                g.EndFigure(true);
            }
            context.DrawGeometry(brush, null, geo);
        }

        internal static string FormatCompactValue(double val, string format)
        {
            if (string.Equals(format, "percent", StringComparison.OrdinalIgnoreCase))
                return $"{Math.Round(val, 1).ToString("0.#", CultureInfo.InvariantCulture)}%";

            return val.ToString("N0", CultureInfo.InvariantCulture);
        }

        private string FormatValue(double val) => FormatCompactValue(val, _format);
    }

    // ── Monotone Cubic Spline (`curveMonotoneX`) for smooth curves & dots ──────
    private sealed class MonotoneSpline
    {
        public IReadOnlyList<Point> Points { get; }
        public IReadOnlyList<Point> BasePoints { get; }
        public int Count => Points.Count;

        private readonly double[] _tangents;
        private readonly double[] _baseTangents;

        public MonotoneSpline(IReadOnlyList<Point> points, IReadOnlyList<Point> basePoints)
        {
            Points = points;
            BasePoints = basePoints;
            _tangents = ComputeMonotoneTangents(points);
            _baseTangents = ComputeMonotoneTangents(basePoints);
        }

        public StreamGeometry? BuildLineGeometry()
        {
            if (Points.Count < 2) return null;
            var geo = new StreamGeometry();
            using var g = geo.Open();
            g.BeginFigure(Points[0], isFilled: false);
            AppendSplineSegments(g, Points, _tangents, reverse: false);
            g.EndFigure(false);
            return geo;
        }

        public StreamGeometry BuildAreaGeometry()
        {
            var geo = new StreamGeometry();
            using var g = geo.Open();
            if (Points.Count < 2) return geo;

            g.BeginFigure(Points[0], isFilled: true);
            AppendSplineSegments(g, Points, _tangents, reverse: false);
            g.LineTo(BasePoints[^1]);
            AppendSplineSegments(g, BasePoints, _baseTangents, reverse: true);
            g.EndFigure(true);
            return geo;
        }

        public double EvaluateY(double x)
        {
            if (Points.Count == 0) return 0;
            if (Points.Count == 1 || x <= Points[0].X) return Points[0].Y;
            if (x >= Points[^1].X) return Points[^1].Y;

            for (var i = 0; i < Points.Count - 1; i++)
            {
                var p0 = Points[i];
                var p1 = Points[i + 1];
                if (x >= p0.X && x <= p1.X)
                {
                    var h = p1.X - p0.X;
                    if (h <= 1e-9) return p0.Y;
                    var u = (x - p0.X) / h;
                    var u2 = u * u;
                    var u3 = u2 * u;
                    return (2 * u3 - 3 * u2 + 1) * p0.Y
                         + (u3 - 2 * u2 + u) * h * _tangents[i]
                         + (-2 * u3 + 3 * u2) * p1.Y
                         + (u3 - u2) * h * _tangents[i + 1];
                }
            }
            return Points[^1].Y;
        }

        private static void AppendSplineSegments(StreamGeometryContext g, IReadOnlyList<Point> pts, double[] t, bool reverse)
        {
            if (!reverse)
            {
                for (var i = 0; i < pts.Count - 1; i++)
                {
                    var p0 = pts[i];
                    var p1 = pts[i + 1];
                    var dx = (p1.X - p0.X) / 3.0;
                    g.CubicBezierTo(
                        new Point(p0.X + dx, p0.Y + t[i] * dx),
                        new Point(p1.X - dx, p1.Y - t[i + 1] * dx),
                        p1);
                }
            }
            else
            {
                for (var i = pts.Count - 2; i >= 0; i--)
                {
                    var p0 = pts[i];
                    var p1 = pts[i + 1];
                    var dx = (p1.X - p0.X) / 3.0;
                    g.CubicBezierTo(
                        new Point(p1.X - dx, p1.Y - t[i + 1] * dx),
                        new Point(p0.X + dx, p0.Y + t[i] * dx),
                        p0);
                }
            }
        }

        private static double[] ComputeMonotoneTangents(IReadOnlyList<Point> pts)
        {
            var n = pts.Count;
            var t = new double[n];
            if (n < 2) return t;

            var slopes = new double[n - 1];
            for (var i = 0; i < n - 1; i++)
            {
                var h = pts[i + 1].X - pts[i].X;
                slopes[i] = Math.Abs(h) < 1e-9 ? 0 : (pts[i + 1].Y - pts[i].Y) / h;
            }

            if (n == 2)
            {
                t[0] = slopes[0];
                t[1] = slopes[0];
                return t;
            }

            t[0] = slopes[0];
            for (var i = 1; i < n - 1; i++)
            {
                var s0 = slopes[i - 1];
                var s1 = slopes[i];
                if (s0 * s1 <= 0)
                    t[i] = 0;
                else
                    t[i] = 2.0 * s0 * s1 / (s0 + s1);
            }
            t[n - 1] = slopes[n - 2];
            return t;
        }
    }

    private static double EaseOutCubic(double t)
    {
        var clamped = Math.Clamp(t, 0, 1);
        var inv = 1.0 - clamped;
        return 1.0 - inv * inv * inv;
    }

    private static StreamGeometry BuildAnnularSector(double cx, double cy, double outerR, double innerR, double startRad, double endRad)
    {
        var sweep = endRad - startRad;
        if (sweep >= Math.PI * 1.999)
            endRad = startRad + Math.PI * 1.999;

        var isLarge = (endRad - startRad) > Math.PI;
        var p1 = new Point(cx + outerR * Math.Cos(startRad), cy + outerR * Math.Sin(startRad));
        var p2 = new Point(cx + outerR * Math.Cos(endRad), cy + outerR * Math.Sin(endRad));

        var geo = new StreamGeometry();
        using var g = geo.Open();
        if (innerR <= 0.01)
        {
            g.BeginFigure(new Point(cx, cy), isFilled: true);
            g.LineTo(p1);
            g.ArcTo(p2, new Size(outerR, outerR), 0, isLarge, SweepDirection.Clockwise);
            g.LineTo(new Point(cx, cy));
            g.EndFigure(true);
        }
        else
        {
            var p3 = new Point(cx + innerR * Math.Cos(endRad), cy + innerR * Math.Sin(endRad));
            var p4 = new Point(cx + innerR * Math.Cos(startRad), cy + innerR * Math.Sin(startRad));
            g.BeginFigure(p1, isFilled: true);
            g.ArcTo(p2, new Size(outerR, outerR), 0, isLarge, SweepDirection.Clockwise);
            g.LineTo(p3);
            g.ArcTo(p4, new Size(innerR, innerR), 0, isLarge, SweepDirection.CounterClockwise);
            g.EndFigure(true);
        }
        return geo;
    }

    private static void DrawTooltipCard(
        DrawingContext context,
        OpenUITheme theme,
        double hostWidth,
        double hostHeight,
        string title,
        IReadOnlyList<(Color Color, string Key, string Value)> items,
        Point anchor,
        bool twoItemsVertical,
        bool placeBelow = false)
    {
        var titleFt = MakeText(title, 12, theme.TextPrimary, FontWeight.Medium);
        var renderedItems = new List<(Color Color, FormattedText KeyFt, FormattedText ValFt)>(items.Count);

        const double swatchSize = 10;
        const double swatchGap = 6;
        var contentW = titleFt.Width;
        var itemsH = 0.0;

        foreach (var item in items)
        {
            var kFt = MakeText(item.Key, 12, theme.TextSecondary);
            var vFt = MakeText(item.Value, 12, theme.TextPrimary, FontWeight.SemiBold);
            renderedItems.Add((item.Color, kFt, vFt));

            if (twoItemsVertical)
            {
                contentW = Math.Max(contentW, swatchSize + swatchGap + Math.Max(kFt.Width, vFt.Width));
                itemsH += kFt.Height + 4 + vFt.Height + 8;
            }
            else
            {
                contentW = Math.Max(contentW, swatchSize + swatchGap + kFt.Width + 16 + vFt.Width);
                itemsH += Math.Max(kFt.Height, vFt.Height) + 6;
            }
        }

        if (renderedItems.Count > 0)
            itemsH -= twoItemsVertical ? 8 : 6;

        const double padX = 10;
        const double padY = 8;
        var boxW = Math.Max(128, contentW + padX * 2);
        var boxH = padY * 2 + titleFt.Height + 13 + itemsH;

        var boxX = anchor.X + 14;
        if (boxX + boxW > hostWidth - 6)
            boxX = Math.Max(6, anchor.X - boxW - 14);
        double boxY;
        if (placeBelow)
        {
            boxY = anchor.Y + 14;
            if (boxY + boxH > hostHeight - 6)
            {
                boxY = anchor.Y - boxH - 14 >= 6
                    ? anchor.Y - boxH - 14
                    : Math.Max(6, hostHeight - boxH - 6);
            }
        }
        else
        {
            boxY = Math.Clamp(anchor.Y - 8, 6, Math.Max(6, hostHeight - boxH - 6));
        }

        var boxRect = new Rect(boxX, boxY, boxW, boxH);
        // Subtle ambient drop shadow matching portalTooltipStyles
        context.DrawRectangle(
            new SolidColorBrush(Color.FromArgb(14, 0, 0, 0)),
            null,
            new Rect(boxX, boxY + 2, boxW, boxH),
            10,
            10);
        context.DrawRectangle(
            new SolidColorBrush(Color.FromArgb(8, 0, 0, 0)),
            null,
            new Rect(boxX, boxY + 4, boxW, boxH),
            10,
            10);

        context.DrawRectangle(
            OpenUITheme.Brush(theme.IsDark ? theme.SurfaceElevated : theme.Surface),
            new Pen(OpenUITheme.Brush(theme.BorderDefault), 1),
            boxRect,
            10,
            10);

        var curY = boxY + padY;
        context.DrawText(titleFt, new Point(boxX + padX, curY));
        curY += titleFt.Height + 6;

        context.DrawLine(
            new Pen(OpenUITheme.Brush(theme.BorderDefault), 1),
            new Point(boxX + padX, curY),
            new Point(boxRect.Right - padX, curY));
        curY += 7;

        foreach (var item in renderedItems)
        {
            context.DrawRectangle(
                OpenUITheme.Brush(item.Color),
                null,
                new Rect(boxX + padX, curY + 2, swatchSize, swatchSize),
                2,
                2);
            if (twoItemsVertical)
            {
                context.DrawText(item.KeyFt, new Point(boxX + padX + swatchSize + swatchGap, curY));
                curY += item.KeyFt.Height + 4;
                context.DrawText(item.ValFt, new Point(boxX + padX + swatchSize + swatchGap, curY));
                curY += item.ValFt.Height + 8;
            }
            else
            {
                context.DrawText(item.KeyFt, new Point(boxX + padX + swatchSize + swatchGap, curY));
                context.DrawText(item.ValFt, new Point(boxRect.Right - padX - item.ValFt.Width, curY));
                curY += Math.Max(item.KeyFt.Height, item.ValFt.Height) + 6;
            }
        }
    }

    private static FormattedText MakeText(string text, double size, Color color, FontWeight weight = FontWeight.Normal) =>
        new(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, weight),
            size,
            new SolidColorBrush(color));
}
