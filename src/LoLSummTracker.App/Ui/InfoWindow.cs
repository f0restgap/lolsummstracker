using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace LoLSummTracker.App.Ui;

internal static class InfoWindow
{
    public static Window Create(string title, string body)
    {
        var text = new TextBlock
        {
            Text = body,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A)),
        };

        var panel = new Border
        {
            Padding = new Thickness(16),
            Child = text,
        };

        return new Window
        {
            Title = title,
            Content = panel,
            Width = 520,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.CanResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ShowInTaskbar = true,
        };
    }
}
