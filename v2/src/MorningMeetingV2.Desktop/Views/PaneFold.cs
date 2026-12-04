using System.Windows;
using System.Windows.Controls;

namespace MorningMeetingV2.Desktop.Views;

internal static class PaneFold
{
    public static void Toggle(ColumnDefinition column, double star, UIElement body, Button button)
    {
        if (column.Width.IsAbsolute)
        {
            column.Width = new GridLength(star, GridUnitType.Star);
            body.Visibility = Visibility.Visible;
            button.Content = "◀";
        }
        else
        {
            column.Width = new GridLength(44);
            body.Visibility = Visibility.Collapsed;
            button.Content = "▶";
        }
    }
}
