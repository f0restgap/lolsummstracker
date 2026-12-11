using System.Windows;
using System.Windows.Controls;
using LoLSummTracker.Core.Settings;
using TextBox = System.Windows.Controls.TextBox;

namespace LoLSummTracker.App.Ui;

/// <summary>
/// Minimal settings surface: the cancel debounce used when a running cooldown is clicked again, plus
/// whether Windows should launch the app at sign-in.
/// </summary>
public sealed class SettingsWindow : Window
{
    private readonly TextBox _debounce;
    private readonly CheckBox _startWithWindows;

    public SettingsWindow(AppSettings settings)
    {
        Title = "Settings";
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _debounce = new TextBox
        {
            Text = settings.CancelDebounceMs.ToString(),
            Margin = new Thickness(0, 2, 0, 10),
        };

        _startWithWindows = new CheckBox
        {
            Content = "Start Gankable with Windows",
            IsChecked = settings.StartWithWindows,
            Margin = new Thickness(0, 0, 0, 12),
        };

        var save = new Button
        {
            Content = "Save",
            Width = 80,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
        };
        save.Click += (_, _) => TryAccept();

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock
        {
            Text = $"Cancel debounce, ms ({AppSettings.MinCancelDebounceMs}-{AppSettings.MaxCancelDebounceMs})",
        });
        panel.Children.Add(_debounce);
        panel.Children.Add(_startWithWindows);
        panel.Children.Add(save);

        Content = panel;
    }

    public int AcceptedDebounce { get; private set; }

    public bool AcceptedStartWithWindows { get; private set; }

    private void TryAccept()
    {
        if (!int.TryParse(_debounce.Text, out var debounce)
            || debounce < AppSettings.MinCancelDebounceMs
            || debounce > AppSettings.MaxCancelDebounceMs)
        {
            MessageBox.Show(
                $"Cancel debounce must be a whole number between {AppSettings.MinCancelDebounceMs} and {AppSettings.MaxCancelDebounceMs}.",
                "Settings", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        AcceptedDebounce = debounce;
        AcceptedStartWithWindows = _startWithWindows.IsChecked == true;
        DialogResult = true;
    }
}
