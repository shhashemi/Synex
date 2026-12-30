using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Synex.Client.Themes;

/// <summary>
/// Resolves a navigation item's <c>IconKey</c> (e.g. "Icon.Games") to the
/// matching <c>StreamGeometry</c> resource declared in Icons.xaml.
/// </summary>
public sealed class IconKeyConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string key ? Application.Current.TryFindResource(key) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
