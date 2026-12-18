using System.ComponentModel;
using System.Runtime.CompilerServices;
using iConsole.Controls;
using iConsole.Localization;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The offset typed in the Go to offset dialog and the line under the box that says why it was not taken. An offset is a decimal
/// number, or a hexadecimal one written as <c>0x1F</c> or <c>1Fh</c>, read by the same parser as the original's hex dump.
/// </summary>
public sealed class GoToOffsetModel : INotifyPropertyChanged
{
    private string _offset = "0x0";
    private string _message = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The text in the box: it opens holding <c>0x0</c>, and is bound two ways to it.</summary>
    public string Offset
    {
        get => _offset;
        set => Set(ref _offset, value);
    }

    /// <summary>Empty, or why the offset was not taken.</summary>
    public string Message
    {
        get => _message;
        set => Set(ref _message, value);
    }

    /// <summary>Reads the box as an offset. False when it holds no offset.</summary>
    public bool TryGetOffset(out long offset) => HexViewer.TryParseOffset(Offset, out offset);

    /// <summary>The words that say the box did not hold an offset.</summary>
    public static string NotAnOffset => UiText.Get("Msg.EnterOffset", "Enter an offset: a number, or a hex number as 0x1F or 1Fh.");

    private bool Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}
