using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PTICA;

// Класс StringToVisibilityConverter: конвертер строки в видимость WPF.
public sealed class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
