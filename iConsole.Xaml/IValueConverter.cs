using System.Globalization;

namespace iConsole.Xaml;

/// <summary>
/// Converts a bound value on its way to the control, and back for a two-way binding, as WPF's <c>System.Windows.Data.IValueConverter</c>
/// does. A binding names one with <c>Converter={x:Static local:Converters.Upper}</c>, a static field or property that holds an instance.
/// </summary>
public interface IValueConverter
{
    /// <summary>The source value as a value of <paramref name="targetType"/>, the type of the control's property.</summary>
    object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture);

    /// <summary>The control's value as a value of <paramref name="targetType"/>, the type of the source property.</summary>
    object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture);
}
