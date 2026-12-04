using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;

namespace MorningMeetingV2.Desktop.Converters;

public class IdToDisplayNameConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values is not { Length: >= 2 })
            return "";

        var id = values[0] switch
        {
            long l => l,
            int i => i,
            _ => 0L
        };
        if (id <= 0)
            return "";

        if (values[1] is not IEnumerable items)
            return id.ToString();

        foreach (var item in items)
        {
            if (item is null)
                continue;
            var type = item.GetType();
            var idProp = type.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
            var nameProp = type.GetProperty("Name", BindingFlags.Public | BindingFlags.Instance);
            if (idProp?.GetValue(item) is not long itemId || itemId != id)
                continue;
            if (nameProp?.GetValue(item) is string name)
                return name;
        }

        return id.ToString();
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
