using System.Globalization;
using System.Windows.Data;

namespace EDAI.UI.Converters;

public class BoolToExpandArrowConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? "▾" : "▸";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
