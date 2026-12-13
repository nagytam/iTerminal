using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The number typed in the Go to line dialog, and the line it names.</summary>
public sealed class GoToLineModel : INotifyPropertyChanged
{
    private string _line = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The text the user typed: bound two ways to the text box.</summary>
    public string Line
    {
        get => _line;
        set
        {
            _line = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Line)));
        }
    }

    /// <summary>The line the text names, or null while the text is not a line of the file.</summary>
    public long? Target => long.TryParse(Line.Trim(), out var number) && number >= 1 ? number : null;

    public string Footer => "Enter go   Esc cancel";
}
