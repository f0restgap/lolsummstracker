using System.Globalization;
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
    private const double PortraitSize = 28;
    private const double CellHeight = 40;
    private const double StandardCellWidth = 40;
    private const double CompactCellWidth = 26;

    private static readonly Brush PanelBackground = new SolidColorBrush(Color.FromArgb(0xD8, 0x0D, 0x11, 0x17));
    private static readonly Brush PanelBorder = new SolidColorBrush(Color.FromArgb(0x4D, 0xFF, 0xFF, 0xFF));
    private static readonly Brush MutedText = new SolidColorBrush(Color.FromArgb(0xB3, 0xE6, 0xED, 0xF3));
    private static readonly Brush RunningStripBackground = new SolidColorBrush(Color.FromArgb(0xE6, 0x7A, 0x1F, 0x1F));
    private static readonly Brush IdleBackground = new SolidColorBrush(Color.FromArgb(0xFF, 0x1F, 0x26, 0x2F));
    private static readonly Brush RuneActiveBackground = new SolidColorBrush(Color.FromArgb(0xFF, 0x2C, 0x5F, 0x8A));
    private static readonly Brush HoverBorder = new SolidColorBrush(Color.FromArgb(0xFF, 0x7C, 0xC4, 0xFF));
    private static readonly ImageSource? CosmicInsightIcon = LoadCosmicInsightIcon();

    private readonly AppController _controller;
    private readonly ChampionImageService _images;
    private readonly DispatcherTimer _timer;
    private readonly StackPanel _rows = new();
    private readonly Dictionary<(string PlayerKey, SpellSlot Slot), CellVisuals> _cells = new();
    private readonly Dictionary<(string PlayerKey, int Slot), CellVisuals> _itemCells = new();
    private readonly Dictionary<string, Border> _runeControls = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Image> _portraits = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RoleQuestBadgeVisuals> _roleQuestBadges = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LevelBadgeVisuals> _levelBadges = new(StringComparer.Ordinal);
    private Border? _done;
    private Border? _clock;
    private HwndSource? _source;
    private bool _suppressPositionSave;
    private double _lastWidth;

    private sealed class CellVisuals
    {
        public required Border Cell { get; init; }

        public required Image Icon { get; init; }

        public required Ellipse IconPlaceholder { get; init; }

        public required TextBlock UnsupportedText { get; init; }

        public required Border TimeStrip { get; init; }

        public required TextBlock TimeText { get; init; }

        public string? SpellKey { get; set; }

        public int? ItemIconId { get; set; }

        /// <summary>Item cells load their icon once, the first time the row owns the item.</summary>
        public bool IconPainted { get; set; }
    }

    private sealed class RoleQuestBadgeVisuals
    {
        public required Border Badge { get; init; }

        public required Image Icon { get; init; }

        public required Ellipse IconPlaceholder { get; init; }

        public int? IconItemId { get; set; }
    }

    private sealed class LevelBadgeVisuals
    {
        public required Border Badge { get; init; }

        public required TextBlock Text { get; init; }
    }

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

        SizeChanged += (_, _) => ClampToWorkArea();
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
        var header = new DockPanel { LastChildFill = false, Margin = new Thickness(2, 0, 2, 6) };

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
        };
        DockPanel.SetDock(drag, Dock.Left);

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

        var clockFace = new Grid { Width = 14, Height = 14 };
        clockFace.Children.Add(new Ellipse
        {
            Width = 12,
            Height = 12,
            Stroke = MutedText,
            StrokeThickness = 1.1,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        });
        clockFace.Children.Add(new Line
        {
            X1 = 7,
            Y1 = 7,
            X2 = 7,
            Y2 = 4,
            Stroke = MutedText,
            StrokeThickness = 1.1,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
        });
        clockFace.Children.Add(new Line
        {
            X1 = 7,
            Y1 = 7,
            X2 = 9.5,
            Y2 = 8.2,
            Stroke = MutedText,
            StrokeThickness = 1.1,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
        });

        var clock = new Border
        {
            Tag = InteractiveTag,
            Width = 20,
            Height = 20,
            Margin = new Thickness(0, 0, 4, 0),
            CornerRadius = new CornerRadius(3),
            Background = IdleBackground,
            BorderThickness = new Thickness(1),
            BorderBrush = PanelBorder,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            Child = clockFace,
        };
        clock.MouseLeftButtonUp += (_, _) =>
        {
            _controller.ToggleTimeDisplay();
            Render();
        };
        clock.MouseEnter += (_, _) => clock.BorderBrush = HoverBorder;
        clock.MouseLeave += (_, _) => clock.BorderBrush = PanelBorder;
        DockPanel.SetDock(clock, Dock.Right);
        _clock = clock;

        header.Children.Add(drag);
        header.Children.Add(done);
        header.Children.Add(clock);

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
            Child = stack,
        };
    }

    private void Render()
    {
        var view = OverlayPresenter.Build(
            _controller.Enemies,
            _controller.Engine,
            _controller.Snapshot?.GameTime ?? 0,
            _controller.Status,
            _controller.ShowUpTimes);

        if (!view.ShowRows)
        {
            _rows.Children.Clear();
            _cells.Clear();
            _itemCells.Clear();
            _runeControls.Clear();
            _portraits.Clear();
            _roleQuestBadges.Clear();
            _levelBadges.Clear();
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

        if (_clock is not null)
        {
            _clock.Background = _controller.ShowUpTimes ? RuneActiveBackground : IdleBackground;
        }

        var keys = view.Rows.Select(RowSignature).ToList();
        if (!RowsMatch(keys))
        {
            RebuildRows(view.Rows);
        }

        foreach (var row in view.Rows)
        {
            ApplyCell((row.PlayerKey, SpellSlot.One), row.One);
            ApplyCell((row.PlayerKey, SpellSlot.Two), row.Two);
            if (row.Quest is not null)
            {
                ApplyCell((row.PlayerKey, SpellSlot.Three), row.Quest);
            }

            ApplyRoleQuestBadge(row.PlayerKey, row.RoleQuestBadge);
            ApplyLevelBadge(row.PlayerKey, row.LevelBadge);
            ApplyRune(row.PlayerKey, row.RuneHasteMarked, view.RuneCheckActive);

            var items = row.Items;
            for (var slot = 0; slot < items.Count; slot++)
            {
                ApplyItemCell((row.PlayerKey, slot), items[slot]);
            }
        }
    }

    private void ApplyRune(string playerKey, bool marked, bool checkActive)
    {
        if (!_runeControls.TryGetValue(playerKey, out var control))
        {
            return;
        }

        if (!checkActive)
        {
            control.Visibility = Visibility.Collapsed;
            control.Tag = null;
            return;
        }

        control.Visibility = Visibility.Visible;
        control.Tag = InteractiveTag;
        control.Cursor = Cursors.Hand;
        control.Background = marked ? RuneActiveBackground : IdleBackground;
        control.BorderBrush = PanelBorder;
        control.Opacity = marked ? 1 : 0.55;
    }

    private void ApplyRoleQuestBadge(string playerKey, RoleQuestBadgeView? view)
    {
        if (!_roleQuestBadges.TryGetValue(playerKey, out var visuals))
        {
            return;
        }

        if (view is null)
        {
            visuals.Badge.Visibility = Visibility.Collapsed;
            visuals.Badge.Tag = null;
            visuals.Badge.Cursor = Cursors.Arrow;
            visuals.Badge.BorderBrush = PanelBorder;
            return;
        }

        visuals.Badge.Visibility = Visibility.Visible;
        visuals.Badge.Tag = view.Interactive ? InteractiveTag : null;
        visuals.Badge.Cursor = view.Interactive ? Cursors.Hand : Cursors.Arrow;
        visuals.Badge.Background = view.Complete ? RuneActiveBackground : IdleBackground;
        visuals.Badge.Opacity = view.Complete ? 1.0 : 0.55;
        if (!view.Interactive)
        {
            visuals.Badge.BorderBrush = PanelBorder;
        }

        if (visuals.IconItemId != view.IconItemId)
        {
            visuals.IconItemId = view.IconItemId;
            visuals.Icon.Source = null;
            visuals.IconPlaceholder.Visibility = Visibility.Visible;
            _ = LoadRoleQuestBadgeIconAsync(visuals, view.IconItemId);
        }
    }

    private async Task LoadRoleQuestBadgeIconAsync(RoleQuestBadgeVisuals visuals, int itemId)
    {
        var source = await _images.GetItemIconAsync(itemId).ConfigureAwait(true);
        if (source is null || visuals.IconItemId != itemId)
        {
            return;
        }

        visuals.Icon.Source = source;
        visuals.IconPlaceholder.Visibility = Visibility.Collapsed;
    }

    private void ApplyLevelBadge(string playerKey, LevelBadgeView? view)
    {
        if (!_levelBadges.TryGetValue(playerKey, out var visuals))
        {
            return;
        }

        if (view is null)
        {
            visuals.Badge.Visibility = Visibility.Collapsed;
            visuals.Badge.Tag = null;
            visuals.Badge.Cursor = Cursors.Arrow;
            visuals.Badge.BorderBrush = PanelBorder;
            return;
        }

        visuals.Badge.Visibility = Visibility.Visible;
        visuals.Badge.Tag = InteractiveTag;
        visuals.Badge.Cursor = Cursors.Hand;
        visuals.Badge.BorderBrush = PanelBorder;
        visuals.Text.Text = view.Known ? view.Level.ToString(CultureInfo.InvariantCulture) : "?";
        visuals.Text.Foreground = view.Known ? MutedText : HoverBorder;
    }

    private void ApplyCell((string PlayerKey, SpellSlot Slot) key, CellView cellView)
    {
        if (!_cells.TryGetValue(key, out var visuals))
        {
            return;
        }

        if (!string.Equals(visuals.SpellKey, cellView.SpellKey, StringComparison.Ordinal)
            || visuals.ItemIconId != cellView.ItemIconId)
        {
            visuals.SpellKey = cellView.SpellKey;
            visuals.ItemIconId = cellView.ItemIconId;
            PaintSpellIcon(visuals);
        }

        visuals.TimeText.Text = cellView.TimeText;
        visuals.TimeStrip.Visibility = cellView.IsRunning ? Visibility.Visible : Visibility.Collapsed;

        var opacity = cellView.IsRunning ? 0.4 : 1.0;
        visuals.Icon.Opacity = opacity;
        visuals.IconPlaceholder.Opacity = opacity;
        visuals.UnsupportedText.Opacity = opacity;
    }

    private void ApplyItemCell((string PlayerKey, int Slot) key, ItemCellView itemView)
    {
        if (!_itemCells.TryGetValue(key, out var visuals))
        {
            return;
        }

        if (itemView.State == ItemCellState.Hidden)
        {
            // An empty slot still occupies layout space so the rune control never shifts, but the
            // blank cell is not hit-testable.
            visuals.Cell.Visibility = Visibility.Hidden;
            visuals.Cell.Tag = null;
            visuals.Cell.Cursor = Cursors.Arrow;
            visuals.TimeStrip.Visibility = Visibility.Collapsed;
            visuals.TimeText.Text = string.Empty;
            visuals.Icon.Source = null;
            visuals.IconPlaceholder.Visibility = Visibility.Collapsed;
            visuals.UnsupportedText.Visibility = Visibility.Collapsed;
            visuals.ItemIconId = null;
            visuals.IconPainted = false;
            return;
        }

        visuals.Cell.Visibility = Visibility.Visible;
        visuals.Cell.Tag = InteractiveTag;
        visuals.Cell.Cursor = Cursors.Hand;

        if (visuals.ItemIconId != itemView.ItemId)
        {
            visuals.ItemIconId = itemView.ItemId;
            visuals.IconPainted = false;
        }

        if (!visuals.IconPainted)
        {
            visuals.IconPainted = true;
            PaintSpellIcon(visuals);
        }

        visuals.TimeText.Text = itemView.TimeText;
        visuals.TimeStrip.Visibility = itemView.IsRunning ? Visibility.Visible : Visibility.Collapsed;

        var opacity = itemView.IsRunning ? 0.4 : 1.0;
        visuals.Icon.Opacity = opacity;
        visuals.IconPlaceholder.Opacity = opacity;
        visuals.UnsupportedText.Opacity = opacity;
    }

    private void PaintSpellIcon(CellVisuals visuals)
    {
        visuals.Icon.Source = null;

        if (visuals.ItemIconId is int itemIconId)
        {
            visuals.IconPlaceholder.Visibility = Visibility.Visible;
            visuals.UnsupportedText.Visibility = Visibility.Collapsed;
            _ = LoadItemIconAsync(visuals, itemIconId);
            return;
        }

        if (visuals.SpellKey is null)
        {
            visuals.IconPlaceholder.Visibility = Visibility.Collapsed;
            visuals.UnsupportedText.Visibility = Visibility.Visible;
            return;
        }

        visuals.UnsupportedText.Visibility = Visibility.Collapsed;
        visuals.IconPlaceholder.Visibility = Visibility.Visible;
        _ = LoadSpellIconAsync(visuals, visuals.SpellKey);
    }

    private async Task LoadSpellIconAsync(CellVisuals visuals, string spellKey)
    {
        var source = await _images.GetSpellIconAsync(spellKey).ConfigureAwait(true);
        if (source is null
            || visuals.ItemIconId is not null
            || !string.Equals(visuals.SpellKey, spellKey, StringComparison.Ordinal))
        {
            return;
        }

        visuals.Icon.Source = source;
        visuals.IconPlaceholder.Visibility = Visibility.Collapsed;
    }

    private async Task LoadItemIconAsync(CellVisuals visuals, int itemId)
    {
        var source = await _images.GetItemIconAsync(itemId).ConfigureAwait(true);
        if (source is null || visuals.ItemIconId != itemId)
        {
            return;
        }

        visuals.Icon.Source = source;
        visuals.IconPlaceholder.Visibility = Visibility.Collapsed;
    }

    private List<string> _renderedKeys = new();

    private bool RowsMatch(IReadOnlyList<string> keys) => _renderedKeys.SequenceEqual(keys, StringComparer.Ordinal);

    private static string RowSignature(EnemyRowView row) =>
        $"{row.PlayerKey}|{row.ChampionImageKey}|{(row.Quest is null ? "two" : "three")}|{string.Join(",", row.Items.Select(item => item.ItemId ?? 0))}";

    private void RebuildRows(IReadOnlyList<EnemyRowView> rows)
    {
        _rows.Children.Clear();
        _cells.Clear();
        _itemCells.Clear();
        _runeControls.Clear();
        _portraits.Clear();
        _roleQuestBadges.Clear();
        _levelBadges.Clear();
        _renderedKeys = rows.Select(RowSignature).ToList();

        foreach (var rowView in rows)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 2, 0, 0),
            };

            // Three compact cells occupy exactly the width of two standard cells, so a Top row with
            // the bonus Teleport does not leave an empty spell column in every other row.
            var compactCells = rowView.Quest is not null;
            row.Children.Add(BuildPortrait(rowView.PlayerKey, rowView.ChampionName, rowView.ChampionImageKey));
            row.Children.Add(BuildCell(rowView.PlayerKey, SpellSlot.One, compactCells));
            row.Children.Add(BuildCell(rowView.PlayerKey, SpellSlot.Two, compactCells));
            if (rowView.Quest is not null)
            {
                row.Children.Add(BuildCell(rowView.PlayerKey, SpellSlot.Three, compact: true));
            }

            // Item slots sit between the spell cells and the rune control, so an item column does
            // not shift when the rune-check control disappears after Done.
            for (var slot = 0; slot < rowView.Items.Count; slot++)
            {
                row.Children.Add(BuildItemCell(rowView.PlayerKey, slot, rowView.Items[slot].ItemId));
            }

            row.Children.Add(BuildRuneControl(rowView.PlayerKey));
            _rows.Children.Add(row);
        }
    }

    /// <summary>
    /// Champion portrait. Shows a placeholder until the image arrives so the row never changes size.
    /// </summary>
    private FrameworkElement BuildPortrait(string playerKey, string championName, string? championImageKey)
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

        var badgeIcon = new Image
        {
            Width = 10,
            Height = 10,
            Stretch = Stretch.UniformToFill,
        };

        var badgePlaceholder = new Ellipse
        {
            Width = 4,
            Height = 4,
            Fill = MutedText,
            Visibility = Visibility.Collapsed,
        };

        var badgeHost = new Grid { Width = 10, Height = 10 };
        badgeHost.Children.Add(badgePlaceholder);
        badgeHost.Children.Add(badgeIcon);

        var badge = new Border
        {
            Width = 12,
            Height = 12,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 1, 1),
            CornerRadius = new CornerRadius(2),
            Background = IdleBackground,
            BorderThickness = new Thickness(1),
            BorderBrush = PanelBorder,
            Visibility = Visibility.Collapsed,
            Child = badgeHost,
        };
        badge.MouseLeftButtonUp += OnRoleQuestBadgeClick;
        badge.MouseEnter += (_, _) =>
        {
            if (badge.Tag is string)
            {
                badge.BorderBrush = HoverBorder;
            }
        };
        badge.MouseLeave += (_, _) => badge.BorderBrush = PanelBorder;

        host.Children.Add(badge);
        _roleQuestBadges[playerKey] = new RoleQuestBadgeVisuals
        {
            Badge = badge,
            Icon = badgeIcon,
            IconPlaceholder = badgePlaceholder,
        };

        // Teleport's cooldown scales with level, and the game does not always report one, so the
        // level is shown and adjustable right where the user looks for that enemy.
        var levelText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 8,
            FontWeight = FontWeights.SemiBold,
            Foreground = MutedText,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var levelBadge = new Border
        {
            Width = 14,
            Height = 12,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(1, 0, 0, 1),
            CornerRadius = new CornerRadius(2),
            Background = IdleBackground,
            BorderThickness = new Thickness(1),
            BorderBrush = PanelBorder,
            Visibility = Visibility.Collapsed,
            Cursor = Cursors.Hand,
            Child = levelText,
        };
        levelBadge.MouseLeftButtonUp += OnLevelBadgeClick;
        levelBadge.MouseRightButtonUp += OnLevelBadgeClick;
        levelBadge.MouseWheel += OnLevelBadgeWheel;
        levelBadge.MouseEnter += (_, _) =>
        {
            if (levelBadge.Tag is string)
            {
                levelBadge.BorderBrush = HoverBorder;
            }
        };
        levelBadge.MouseLeave += (_, _) => levelBadge.BorderBrush = PanelBorder;

        host.Children.Add(levelBadge);
        _levelBadges[playerKey] = new LevelBadgeVisuals
        {
            Badge = levelBadge,
            Text = levelText,
        };

        var frame = new Border
        {
            Width = PortraitSize,
            Height = PortraitSize,
            CornerRadius = new CornerRadius(3),
            Background = IdleBackground,
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = host,
        };

        _portraits[playerKey] = image;
        _ = LoadPortraitAsync(championName, championImageKey, image, placeholder);

        return frame;
    }

    private async Task LoadPortraitAsync(
        string championName,
        string? championImageKey,
        Image image,
        TextBlock placeholder)
    {
        var source = await _images.GetAsync(championName, championImageKey).ConfigureAwait(true);
        if (source is null)
        {
            return;
        }

        image.Source = source;
        placeholder.Visibility = Visibility.Collapsed;
    }

    private Border BuildCell(string playerKey, SpellSlot slot, bool compact = false)
    {
        var visuals = CreateCellVisuals(compact);
        visuals.Cell.MouseLeftButtonUp += OnCellClick;
        _cells[(playerKey, slot)] = visuals;
        return visuals.Cell;
    }

    private Border BuildItemCell(string playerKey, int slot, int? itemId)
    {
        var visuals = CreateCellVisuals(compact: false);
        visuals.ItemIconId = itemId;
        visuals.Cell.MouseLeftButtonUp += OnItemCellClick;
        visuals.Cell.Tag = itemId is null ? null : InteractiveTag;
        visuals.Cell.Visibility = itemId is null ? Visibility.Hidden : Visibility.Visible;
        _itemCells[(playerKey, slot)] = visuals;
        return visuals.Cell;
    }

    private CellVisuals CreateCellVisuals(bool compact)
    {
        var cellWidth = compact ? CompactCellWidth : StandardCellWidth;
        var hostWidth = cellWidth - 2;
        var hostHeight = CellHeight - 2;

        var icon = new Image
        {
            Width = hostWidth,
            Height = hostWidth,
            Stretch = Stretch.UniformToFill,
        };

        var iconPlaceholder = new Ellipse
        {
            Width = compact ? 8 : 10,
            Height = compact ? 8 : 10,
            Fill = MutedText,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var unsupportedText = new TextBlock
        {
            Text = "?",
            FontSize = compact ? 12 : 16,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
        };

        var iconHost = new Grid { Width = hostWidth, Height = hostHeight, ClipToBounds = true };
        iconHost.Children.Add(iconPlaceholder);
        iconHost.Children.Add(icon);
        iconHost.Children.Add(unsupportedText);

        var timeText = new TextBlock
        {
            Text = string.Empty,
            FontSize = compact ? 7 : 9,
            Foreground = Brushes.White,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var timeStrip = new Border
        {
            Height = 13,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = RunningStripBackground,
            Visibility = Visibility.Collapsed,
            Child = timeText,
        };

        var cellHost = new Grid { Width = hostWidth, Height = hostHeight, ClipToBounds = true };
        cellHost.Children.Add(iconHost);
        cellHost.Children.Add(timeStrip);

        var cell = new Border
        {
            Tag = InteractiveTag,
            Width = cellWidth,
            Height = CellHeight,
            Margin = new Thickness(2, 0, 0, 0),
            CornerRadius = new CornerRadius(3),
            Background = IdleBackground,
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
            Child = cellHost,
        };

        cell.MouseEnter += (_, _) => cell.BorderBrush = HoverBorder;
        cell.MouseLeave += (_, _) => cell.BorderBrush = null;

        return new CellVisuals
        {
            Cell = cell,
            Icon = icon,
            IconPlaceholder = iconPlaceholder,
            UnsupportedText = unsupportedText,
            TimeStrip = timeStrip,
            TimeText = timeText,
        };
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

    private void OnRoleQuestBadgeClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border badge || badge.Tag is not string)
        {
            return;
        }

        string? playerKey = null;
        foreach (var pair in _roleQuestBadges)
        {
            if (ReferenceEquals(pair.Value.Badge, badge))
            {
                playerKey = pair.Key;
                break;
            }
        }

        if (playerKey is null)
        {
            return;
        }

        var enemy = _controller.Enemies.FirstOrDefault(state => state.Key == playerKey);
        if (enemy is null)
        {
            return;
        }

        _controller.ToggleRoleQuest(enemy);
        Render();
    }

    private void OnLevelBadgeClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border badge || badge.Tag is not string)
        {
            return;
        }

        var enemy = FindEnemyByLevelBadge(badge);
        if (enemy is null)
        {
            return;
        }

        _controller.AdjustEnemyLevel(enemy, e.ChangedButton == MouseButton.Right ? -1 : 1);
        e.Handled = true;
        Render();
    }

    private void OnLevelBadgeWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not Border badge || badge.Tag is not string || e.Delta == 0)
        {
            return;
        }

        var enemy = FindEnemyByLevelBadge(badge);
        if (enemy is null)
        {
            return;
        }

        _controller.AdjustEnemyLevel(enemy, e.Delta > 0 ? 1 : -1);
        e.Handled = true;
        Render();
    }

    private PlayerState? FindEnemyByLevelBadge(Border badge)
    {
        foreach (var pair in _levelBadges)
        {
            if (!ReferenceEquals(pair.Value.Badge, badge))
            {
                continue;
            }

            return _controller.Enemies.FirstOrDefault(state => state.Key == pair.Key);
        }

        return null;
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
            if (ReferenceEquals(pair.Value.Cell, cell))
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

    private void OnItemCellClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border cell || cell.Tag is not string)
        {
            return;
        }

        (string PlayerKey, CellVisuals Visuals)? found = null;
        foreach (var pair in _itemCells)
        {
            if (ReferenceEquals(pair.Value.Cell, cell))
            {
                found = (pair.Key.PlayerKey, pair.Value);
                break;
            }
        }

        if (found is null || found.Value.Visuals.ItemIconId is not int itemId)
        {
            return;
        }

        var enemy = _controller.Enemies.FirstOrDefault(state => state.Key == found.Value.PlayerKey);
        if (enemy is null)
        {
            return;
        }

        _controller.ClickItem(enemy, itemId);
        Render();
    }

    /// <summary>
    /// When a new tracked-item slot widens the overlay, a window anchored near the right edge can
    /// grow off screen. Clamp only when the width actually changed, so moving the overlay and the
    /// rune-check resize keep their existing positions. A window the user placed on another monitor
    /// is left alone; <see cref="SystemParameters.WorkArea"/> describes the primary monitor only.
    /// </summary>
    private void ClampToWorkArea()
    {
        if (!IsLoaded || ActualWidth <= 0 || Math.Abs(ActualWidth - _lastWidth) < 0.5)
        {
            return;
        }

        _lastWidth = ActualWidth;
        var area = SystemParameters.WorkArea;
        var center = new Point(Left + ActualWidth / 2, Top + ActualHeight / 2);
        if (center.X < area.Left || center.X > area.Right || center.Y < area.Top || center.Y > area.Bottom)
        {
            return;
        }

        if (Left + ActualWidth > area.Right)
        {
            Left = Math.Max(area.Left, area.Right - ActualWidth);
        }
        else if (Left < area.Left)
        {
            Left = area.Left;
        }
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

