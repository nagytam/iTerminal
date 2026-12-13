using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The file the F4 editor changes: its name, its text as lines, and the save. A save writes the lines back with the file's own
/// line ending, through the application's file system service.
/// </summary>
public sealed class EditorModel(IFileSystemService files, string path) : INotifyPropertyChanged
{
    private string _status = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title => System.IO.Path.GetFileName(path);

    public string FilePath => path;

    /// <summary>The line ending the file was read with, kept for the save.</summary>
    public string LineEnding { get; private set; } = "\n";

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>Reads the file as lines. A file that cannot be read gives no lines and says so in the status.</summary>
    public async Task<IReadOnlyList<string>> LoadAsync()
    {
        var file = await files.ReadFileAsync(path);
        if (file?.Content is null)
        {
            Status = "Cannot read this file.";
            return [];
        }

        var text = Encoding.UTF8.GetString(file.Content);
        LineEnding = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        Status = "Ctrl+S Save   F7 Search   Esc Close";
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
    }

    /// <summary>Writes the lines to the file. The status says whether it worked.</summary>
    public async Task<bool> SaveAsync(IReadOnlyList<string> lines)
    {
        var content = string.Join(LineEnding, lines);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        try
        {
            await files.WriteFileAsync(path, stream);
            Status = $"Saved {Title}.   Ctrl+S Save   F7 Search   Esc Close";
            return true;
        }
        catch (IOException)
        {
            Status = $"Cannot save {Title}.";
            return false;
        }
    }

    private void Set(ref string field, string value, [CallerMemberName] string? name = null)
    {
        if (field == value)
        {
            return;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
