using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The file the F3 viewer shows: its name, and its text as lines. The file comes through the application's file system service, so
/// the viewer reads what the panels show.
/// </summary>
public sealed class ViewerModel(IFileSystemService files, string path) : INotifyPropertyChanged
{
    private string _status = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title => System.IO.Path.GetFileName(path);

    public string Status
    {
        get => _status;
        private set
        {
            _status = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        }
    }

    /// <summary>Reads the file. A file that cannot be read gives no lines and says so in the status.</summary>
    public async Task<IReadOnlyList<string>> LoadAsync()
    {
        var file = await files.ReadFileAsync(path);
        if (file?.Content is null)
        {
            Status = "Cannot read this file.";
            return [];
        }

        var text = Encoding.UTF8.GetString(file.Content);
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        Status = $"{lines.Length} lines   F7 Search   Esc Close";
        return lines;
    }
}
