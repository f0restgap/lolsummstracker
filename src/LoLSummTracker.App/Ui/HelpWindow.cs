using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace LoLSummTracker.App.Ui;

/// <summary>
/// Scrollable in-app reference. Unlike <see cref="InfoWindow"/>, the guide is longer than a small
/// screen, so it scrolls and resizes instead of sizing to its content.
/// </summary>
internal static class HelpWindow
{
    public static Window Create()
    {
        var sections = new StackPanel();

        for (var index = 0; index < HelpContent.Sections.Count; index++)
        {
            var section = HelpContent.Sections[index];

            sections.Children.Add(new TextBlock
            {
                Text = section.Heading,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, index == 0 ? 0 : 16, 0, 6),
            });

            sections.Children.Add(new TextBlock
            {
                Text = section.Body,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                LineHeight = 18,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A)),
            });
        }

        var scroll = new ScrollViewer
        {
            Content = new Border
            {
                Padding = new Thickness(16),
                Child = sections,
            },
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };

        var workArea = SystemParameters.WorkArea;

        return new Window
        {
            Title = "Gankable Help",
            Content = scroll,
            Width = Math.Min(560, workArea.Width - 40),
            Height = Math.Min(640, workArea.Height - 40),
            MinWidth = 360,
            MinHeight = 320,
            ResizeMode = ResizeMode.CanResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ShowInTaskbar = true,
        };
    }
}
