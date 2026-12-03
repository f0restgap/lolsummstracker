using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using LoLSummTracker.App.Interop;
using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;
using LoLSummTracker.Core.Overlay;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;

namespace LoLSummTracker.App.Ui;

/// <summary>
/// Borderless, always-on-top overlay that is clickable only where the spell cells are.
/// </summary>
/// <remarks>
/// Click-through is deliberately per-region rather than whole-window: <c>WS_EX_NOACTIVATE</c> plus
/// <c>MA_NOACTIVATE</c> keeps focus in the game, and <c>WM_NCHITTEST</c> returns
/// <c>HTTRANSPARENT</c> everywhere except the cells and the drag grip, so clicks
/// on empty chrome land in the game.
/// </remarks>
public sealed class OverlayWindow : Window
{
    private const string InteractiveTag = "interactive";
    private const string DragTag = "drag";
    private const double PanelWidth = 152;
    private const double PortraitSize = 28;
    private const string RuneHasteTooltip =
        "Cosmic Insight (+18 rune summoner haste). Press Tab at match start and mark enemies whose spell cooldown is shorter than the base value.";
    private const string RuneHasteLockedTooltip =
        "Cosmic Insight (+18 rune summoner haste), locked for this match.";

    private static readonly Brush PanelBackground = new SolidColorBrush(Color.FromArgb(0xD8, 0x0D, 0x11, 0x17));
    private static readonly Brush PanelBorder = new SolidColorBrush(Color.FromArgb(0x4D, 0xFF, 0xFF, 0xFF));
    private static readonly Brush MutedText = new SolidColorBrush(Color.FromArgb(0xB3, 0xE6, 0xED, 0xF3));
    private static readonly Brush RunningBackground = new SolidColorBrush(Color.FromArgb(0xFF, 0x7A, 0x1F, 0x1F));
    private static readonly Brush IdleBackground = new SolidColorBrush(Color.FromArgb(0xFF, 0x1F, 0x26, 0x2F));
    private static readonly Brush RuneActiveBackground = new SolidColorBrush(Color.FromArgb(0xFF, 0x2C, 0x5F, 0x8A));
    private static readonly Brush HoverBorder = new SolidColorBrush(Color.FromArgb(0xFF, 0x7C, 0xC4, 0xFF));
    private static readonly ImageSource? CosmicInsightIcon = LoadCosmicInsightIcon();

    private readonly AppController _controller;
    private readonly ChampionImageService _images;
    private readonly DispatcherTimer _timer;
    private readonly StackPanel _rows = new();
    private readonly Dictionary<(string PlayerKey, SpellSlot Slot), Border> _cells = new();
    private readonly Dictionary<string, Border> _runeControls = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Image> _portraits = new();
    private Border? _done;
    private HwndSource? _source;
    private bool _suppressPositionSave;

    public OverlayWindow(AppController controller, ChampionImageService images)
    {
        _controller = controller;
        _images = images;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        SnapsToDevicePixels = true;

        Content = BuildContent();

        _controller.StateChanged += (_, _) => Render();
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) =>
        {
            _controller.Tick();
            Render();
        };
        _timer.Start();
    }

    public IntPtr Handle => new WindowInteropHelper(this).Handle;

    public void ApplyOverlayWindowState()
    {
        var handle = new WindowInteropHelper(this).EnsureHandle();
        if (handle == IntPtr.Zero || _source is not null)
        {
            return;
        }

        var exStyle = NativeMethods.GetWindowLong(handle, NativeMethods.GwlExStyle);
        exStyle |= NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate;
        NativeMethods.SetWindowLong(handle, NativeMethods.GwlExStyle, exStyle);

        _source = HwndSource.FromHwnd(handle);
        _source?.AddHook(WndProc);
    }

    public void ShowWithoutActivation()
    {
        Show();
        Topmost = true;
    }

    public void RestorePosition()
    {
        _suppressPositionSave = true;
        if (_controller.Settings.HasOverlayPosition)
        {
            Left = _controller.Settings.OverlayX;
            Top = _controller.Settings.OverlayY;
        }
        else
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - 260;
            Top = area.Top + 120;
        }

        _suppressPositionSave = false;
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);
        if (!_suppressPositionSave && IsLoaded)
        {
            _controller.SaveOverlayPosition((int)Left, (int)Top);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyOverlayWindowState();
    }

    private UIElement BuildContent()
    {
        var header = new DockPanel { LastChildFill = true, Margin = new Thickness(2, 0, 2, 6) };

        // Drawn as shapes rather than a character: a Unicode glyph depends on the font having it,
        // which is how a mojibake'd "≡" ended up rendering as garbage here.
        var grip = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.SizeAll,
        };
        for (var line = 0; line < 3; line++)
        {
            grip.Children.Add(new Border
            {
                Width = 12,
                Height = 1.5,
                Margin = new Thickness(0, 1, 0, 1),
                Background = MutedText,
                CornerRadius = new CornerRadius(0.75),
            });
        }

        var drag = new Border
        {
            Tag = DragTag,
            Background = Brushes.Transparent,
            Padding = new Thickness(6, 2, 6, 2),
            Child = grip,
            ToolTip = "Drag to move",
        };
        DockPanel.SetDock(drag, Dock.Left);

        var title = new TextBlock
        {
            Text = "SUMMONERS",
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = MutedText,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var done = new Border
        {
            Tag = InteractiveTag,
            Background = IdleBackground,
            BorderBrush = PanelBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(4, 1, 4, 1),
            Margin = new Thickness(0, 0, 4, 0),
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
            ToolTip = "Finish rune check. Marks freeze for this match.",
            Child = new TextBlock
            {
                Text = "DONE",
                FontSize = 8,
                FontWeight = FontWeights.SemiBold,
                Foreground = MutedText,
            },
        };
        done.MouseLeftButtonUp += (_, _) =>
        {
            _controller.CompleteRuneCheck();
            Render();
        };
        done.MouseEnter += (_, _) => done.BorderBrush = HoverBorder;
        done.MouseLeave += (_, _) => done.BorderBrush = PanelBorder;
        DockPanel.SetDock(done, Dock.Right);
        _done = done;

        // DockPanel fills the last child, so the title is added last.
        header.Children.Add(drag);
        header.Children.Add(done);
        header.Children.Add(title);

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(_rows);

        return new Border
        {
            Background = PanelBackground,
            BorderBrush = PanelBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(6),
            Width = PanelWidth,
            Child = stack,
        };
    }

    private void Render()
    {
        var view = OverlayPresenter.Build(
            _controller.Enemies,
            _controller.Engine,
            _controller.Snapshot?.GameTime ?? 0,
            _controller.Status);

        if (!view.ShowRows)
        {
            _rows.Children.Clear();
            _cells.Clear();
            _runeControls.Clear();
            _renderedKeys.Clear();
            if (_done is not null)
            {
                _done.Visibility = Visibility.Collapsed;
            }

            return;
        }

        if (_done is not null)
        {
            _done.Visibility = view.RuneCheckActive ? Visibility.Visible : Visibility.Collapsed;
        }

        var keys = view.Rows.Select(r => r.PlayerKey).ToList();
        if (!RowsMatch(keys))
        {
            RebuildRows(view.Rows);
        }

        foreach (var row in view.Rows)
        {
            ApplyCell((row.PlayerKey, SpellSlot.One), row.One);
            ApplyCell((row.PlayerKey, SpellSlot.Two), row.Two);
            ApplyRune(row.PlayerKey, row.RuneHasteMarked, view.RuneCheckActive);
        }
    }

    private void ApplyRune(string playerKey, bool marked, bool checkActive)
    {
        if (!_runeControls.TryGetValue(playerKey, out var control))
        {
            return;
        }

        if (!checkActive && !marked)
        {
            control.Visibility = Visibility.Collapsed;
            control.Tag = null;
            return;
        }

        control.Visibility = Visibility.Visible;
        control.Tag = checkActive ? InteractiveTag : null;
        control.Cursor = checkActive ? Cursors.Hand : Cursors.Arrow;
        control.Background = marked ? RuneActiveBackground : IdleBackground;
        control.BorderBrush = PanelBorder;
        control.Opacity = marked ? 1 : 0.55;
        control.ToolTip = checkActive ? RuneHasteTooltip : RuneHasteLockedTooltip;
    }

    private void ApplyCell((string PlayerKey, SpellSlot Slot) key, CellView cellView)
    {
        if (!_cells.TryGetValue(key, out var cell))
        {
            return;
        }

        var stack = (StackPanel)cell.Child;
        var tokenText = (TextBlock)stack.Children[0];
        var timeText = (TextBlock)stack.Children[1];

        tokenText.Text = cellView.Token;
        timeText.Text = cellView.TimeText;
        cell.Background = cellView.IsRunning ? RunningBackground : IdleBackground;
    }

    private List<string> _renderedKeys = new();

    private bool RowsMatch(IReadOnlyList<string> keys) => _renderedKeys.SequenceEqual(keys, StringComparer.Ordinal);

    private void RebuildRows(IReadOnlyList<EnemyRowView> rows)
    {
        _rows.Children.Clear();
        _cells.Clear();
        _runeControls.Clear();
        _portraits.Clear();
        _renderedKeys = rows.Select(r => r.PlayerKey).ToList();

        foreach (var rowView in rows)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 2, 0, 0),
            };

            row.Children.Add(BuildPortrait(rowView.ChampionName));
            row.Children.Add(BuildCell(rowView.PlayerKey, SpellSlot.One));
            row.Children.Add(BuildCell(rowView.PlayerKey, SpellSlot.Two));
            row.Children.Add(BuildRuneControl(rowView.PlayerKey));
            _rows.Children.Add(row);
        }
    }

    /// <summary>
    /// Champion portrait, with the champion name as tooltip. Shows a placeholder until the image
    /// arrives so the row never changes size.
    /// </summary>
    private FrameworkElement BuildPortrait(string championName)
    {
        var image = new Image
        {
            Width = PortraitSize,
            Height = PortraitSize,
            Stretch = Stretch.UniformToFill,
        };

        var placeholder = new TextBlock
        {
            Text = championName.Length > 0 ? championName[..1].ToUpperInvariant() : "?",
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = MutedText,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var host = new Grid
        {
            Width = PortraitSize,
            Height = PortraitSize,
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Center,
        };
        host.Children.Add(placeholder);
        host.Children.Add(image);

        var frame = new Border
        {
            Width = PortraitSize,
            Height = PortraitSize,
            CornerRadius = new CornerRadius(3),
            Background = IdleBackground,
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = host,
            ToolTip = championName,
        };

        _portraits[championName] = image;
        _ = LoadPortraitAsync(championName, image, placeholder);

        return frame;
    }

    private async Task LoadPortraitAsync(string championName, Image image, TextBlock placeholder)
    {
        var source = await _images.GetAsync(championName).ConfigureAwait(true);
        if (source is null)
        {
            return;
        }

        image.Source = source;
        placeholder.Visibility = Visibility.Collapsed;
    }

    private Border BuildCell(string playerKey, SpellSlot slot)
    {
        var token = new TextBlock
        {
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
        };

        var time = new TextBlock
        {
            FontSize = 9,
            Foreground = MutedText,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            MinHeight = 12,
        };

        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(token);
        stack.Children.Add(time);

        var cell = new Border
        {
            Tag = InteractiveTag,
            Width = 40,
            Height = 36,
            Margin = new Thickness(2, 0, 0, 0),
            CornerRadius = new CornerRadius(3),
            Background = IdleBackground,
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
            Child = stack,
        };

        cell.MouseLeftButtonUp += OnCellClick;
        cell.MouseEnter += (_, _) => cell.BorderBrush = HoverBorder;
        cell.MouseLeave += (_, _) => cell.BorderBrush = null;

        _cells[(playerKey, slot)] = cell;
        return cell;
    }

    private Border BuildRuneControl(string playerKey)
    {
        var icon = new Image
        {
            Width = 14,
            Height = 14,
            Stretch = Stretch.UniformToFill,
            Source = CosmicInsightIcon,
        };

        // Fallback if the embedded asset ever fails to decode, so the control never looks like a
        // spell token.
        var placeholder = new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = MutedText,
            Visibility = CosmicInsightIcon is null ? Visibility.Visible : Visibility.Collapsed,
        };

        var iconHost = new Grid
        {
            Width = 14,
            Height = 14,
            ClipToBounds = true,
        };
        iconHost.Children.Add(placeholder);
        iconHost.Children.Add(icon);

        var control = new Border
        {
            Tag = InteractiveTag,
            Width = 18,
            Height = 36,
            Margin = new Thickness(2, 0, 0, 0),
            CornerRadius = new CornerRadius(3),
            Background = IdleBackground,
            BorderThickness = new Thickness(1),
            BorderBrush = PanelBorder,
            Cursor = Cursors.Hand,
            ToolTip = RuneHasteTooltip,
            Child = iconHost,
        };

        control.MouseLeftButtonUp += (_, _) =>
        {
            if (control.Tag is not string)
            {
                return;
            }

            var enemy = _controller.Enemies.FirstOrDefault(state => state.Key == playerKey);
            if (enemy is not null)
            {
                _controller.ToggleRuneHaste(enemy);
            }

            Render();
        };
        control.MouseEnter += (_, _) =>
        {
            if (control.Tag is string)
            {
                control.BorderBrush = HoverBorder;
            }
        };
        control.MouseLeave += (_, _) => control.BorderBrush = PanelBorder;

        _runeControls[playerKey] = control;
        return control;
    }

    private static ImageSource? LoadCosmicInsightIcon()
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri("pack://application:,,,/Assets/CosmicInsight.png", UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ArgumentException)
        {
            DiagnosticsLog.Write($"rune icon load failed: {ex.Message}");
            return null;
        }
    }

    private void OnCellClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border cell)
        {
            return;
        }

        (string PlayerKey, SpellSlot Slot)? found = null;
        foreach (var pair in _cells)
        {
            if (ReferenceEquals(pair.Value, cell))
            {
                found = pair.Key;
                break;
            }
        }

        if (found is null)
        {
            return;
        }

        var enemy = _controller.Enemies.FirstOrDefault(state => state.Key == found.Value.PlayerKey);
        if (enemy is null)
        {
            return;
        }

        _controller.ClickCell(enemy, found.Value.Slot);
        Render();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case NativeMethods.WmMouseActivate:
                handled = true;
                return new IntPtr(NativeMethods.MaNoActivate);

            case NativeMethods.WmNcHitTest:
                handled = true;
                return new IntPtr(HitTest(lParam));
        }

        return IntPtr.Zero;
    }

    private int HitTest(IntPtr lParam)
    {
        var screenX = (short)(lParam.ToInt32() & 0xFFFF);
        var screenY = (short)((lParam.ToInt32() >> 16) & 0xFFFF);
        var point = PointFromScreen(new Point(screenX, screenY));

        var hit = InputHitTest(point) as DependencyObject;
        var onDrag = false;

        while (hit is not null)
        {
            if (hit is FrameworkElement element && element.Tag is string tag)
            {
                if (tag == InteractiveTag)
                {
                    return NativeMethods.HtClient;
                }

                if (tag == DragTag)
                {
                    onDrag = true;
                }
            }

            hit = VisualTreeHelper.GetParent(hit);
        }

        return onDrag ? NativeMethods.HtCaption : NativeMethods.HtTransparent;
    }
}

