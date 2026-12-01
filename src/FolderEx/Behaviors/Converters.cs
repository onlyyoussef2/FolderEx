using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FolderEx.Behaviors;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Visibility.Visible;
}

public sealed class FillWidthConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 4) return 0.0;

        static double Num(object o) => o is double d ? d : 0.0;
        var value = Num(values[0]);
        var min = Num(values[1]);
        var max = Num(values[2]);
        var width = Num(values[3]);

        if (double.IsNaN(width) || width <= 0) return 0.0;
        if (max - min <= 0) return 0.0;

        var ratio = (value - min) / (max - min);
        return Math.Clamp(ratio, 0, 1) * width;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
