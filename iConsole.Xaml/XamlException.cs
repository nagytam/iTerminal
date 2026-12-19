namespace iConsole.Xaml;

/// <summary>A markup error: an unknown element or property, a bad value, or a binding or command that does not exist.</summary>
public sealed class XamlException(string message, int line) : Exception($"Line {line}: {message}")
{
    /// <summary>The line of the markup the error is on, counted from 1.</summary>
    public int Line { get; } = line;
}
