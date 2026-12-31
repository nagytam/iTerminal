using System.Collections;
using System.Globalization;

namespace iConsole.Xaml;

/// <summary>
/// The converters most pages need, so they are not written again in each application:
/// <c>IsVisible="{Binding IsBusy, Converter={x:Static ix:Converters.Not}}"</c>.
/// </summary>
public static class Converters
{
    /// <summary>The opposite of a boolean, both ways.</summary>
    public static readonly IValueConverter Not = new NotConverter();

    /// <summary>True when the value is something to show: not null, not false, not an empty string or an empty collection.</summary>
    public static readonly IValueConverter HasValue = new HasValueConverter(true);

    /// <summary>The opposite of <see cref="HasValue"/>: for the "nothing here" line of a page.</summary>
    public static readonly IValueConverter IsEmpty = new HasValueConverter(false);

    private sealed class NotConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    }

    private sealed class HasValueConverter(bool wanted) : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => wanted == value switch
        {
            null => false,
            bool flag => flag,
            string text => text.Length > 0,
            ICollection collection => collection.Count > 0,
            IEnumerable sequence => sequence.Cast<object?>().Any(),
            _ => true,
        };

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException("A yes or no cannot be turned back into the value it came from: bind one way.");
    }
}
