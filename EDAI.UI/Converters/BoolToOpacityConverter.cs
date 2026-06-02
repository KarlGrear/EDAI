using System.Globalization;
using System.Windows.Data;

namespace EDAI.UI.Converters;

[ValueConversion(typeof(bool), typeof(double))]
public sealed class BoolToOpacityConverter : IValueConverter
{
    public double TrueValue  { get; set; } = 1.0;
    public double FalseValue { get; set; } = 0.45;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? TrueValue : FalseValue;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
