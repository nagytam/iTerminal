namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The properties of one file or folder: its name, kind, size and modified time, read from the disk when the dialog opens.</summary>
public sealed class PropertiesModel(string path)
{
    private readonly FileSystemInfo _info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);

    public string Name => _info.Name;

    public string Kind => _info is DirectoryInfo ? "Folder" : "File";

    public string Size => _info is FileInfo file ? file.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes" : "-";

    public string Modified => _info.LastWriteTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    public string Location => System.IO.Path.GetDirectoryName(path) ?? string.Empty;

    public string Footer => "Esc to close";
}
