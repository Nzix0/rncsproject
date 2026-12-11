using System.Globalization;
using System.Windows.Data;

namespace RncsProject.Converters;

public sealed class ExpandChevronConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? "⌄" : "›";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
