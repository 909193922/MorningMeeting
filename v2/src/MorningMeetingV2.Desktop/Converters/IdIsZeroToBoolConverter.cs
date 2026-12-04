using System.Globalization;
using System.Windows.Data;

namespace MorningMeetingV2.Desktop.Converters;

/// <summary>Id == 0 → true (e.g. enable editing for new rows).</summary>
public class IdIsZeroToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is long id)
            return id == 0;
        if (value is int i)
            return i == 0;
        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
