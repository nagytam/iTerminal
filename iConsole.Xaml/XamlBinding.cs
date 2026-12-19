using System.Globalization;

namespace iConsole.Xaml;

/// <summary>
/// The conversions the generated code of a binding calls: the <c>Converter</c> and the <c>StringFormat</c> of <c>{Binding}</c>. They are
/// here, not inlined, so the generated code stays one readable line per binding.
/// </summary>
public static class XamlBinding
{
    /// <summary>The source value through <paramref name="converter"/>, as a <typeparamref name="T"/>; null becomes the default of <typeparamref name="T"/>.</summary>
    public static T Convert<T>(IValueConverter converter, object? value, object? parameter)
    {
        ArgumentNullException.ThrowIfNull(converter);
        return As<T>(converter.Convert(value, typeof(T), parameter, CultureInfo.CurrentCulture));
    }

    /// <summary>The control's value back through <paramref name="converter"/>, as the source's <typeparamref name="T"/>.</summary>
    public static T ConvertBack<T>(IValueConverter converter, object? value, object? parameter)
    {
        ArgumentNullException.ThrowIfNull(converter);
        return As<T>(converter.ConvertBack(value, typeof(T), parameter, CultureInfo.CurrentCulture));
    }

    /// <summary>The value formatted by a binding's <c>StringFormat</c>, in the current culture: <c>{0:N0} files</c>, or <c>N0</c> alone.</summary>
    public static string Format(string format, object? value)
    {
        ArgumentNullException.ThrowIfNull(format);
        // WPF accepts a bare format ("N0") as well as a composite one ("{0:N0} files").
        var composite = format.Contains('{', StringComparison.Ordinal) ? format : "{0:" + format + "}";
        return string.Format(CultureInfo.CurrentCulture, composite, value);
    }

    /// <summary>
    /// What an event bound to a command in markup does: <c>ValueChanged="{Command Save}"</c> runs the command, when it can run, with the
    /// event's arguments as its parameter. It is started, not awaited, so the event's raiser (a key handler) returns at once.
    /// </summary>
    public static void RunCommand(global::iConsole.Commands.ICommand? command, object? parameter)
    {
        if (command is not null && command.CanExecute())
        {
            _ = command.RunAsync(parameter);
        }
    }

    private static T As<T>(object? value) => value is null ? default! : (T)value;
}
