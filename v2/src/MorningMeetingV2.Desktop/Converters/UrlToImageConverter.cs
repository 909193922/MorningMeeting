using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace MorningMeetingV2.Desktop.Converters;

public class UrlToImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string url || string.IsNullOrWhiteSpace(url))
            return null;
        try
        {
            var uri = url.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? new Uri(url)
                : new Uri(url, UriKind.RelativeOrAbsolute);
            return new BitmapImage(uri);
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
