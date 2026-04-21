using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;

namespace AvaloniaStudio.Converters;

public class BoolToBgConverter : IValueConverter
{
    public static readonly BoolToBgConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true
            ? new SolidColorBrush(Color.Parse("#FFFFFF"))  // active tab - white
            : new SolidColorBrush(Color.Parse("#ECECEC")); // inactive tab - light gray

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
