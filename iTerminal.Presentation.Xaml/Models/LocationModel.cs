using iConsole.Data;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Go > Location: a folder or a drive's URL to show in the active panel. A local path is a folder; a URL with a scheme (<c>memdrive://</c>,
/// <c>archive://…</c>, <c>sftp://</c>, <c>iphone://…</c>) is opened on its drive.
/// </summary>
public sealed class LocationModel(string current) : ObservableModel
{
    private string _location = string.Empty;
    private string _error = string.Empty;

    public const string Footer = "Enter go  Esc cancel   e.g. memdrive://  /home/me  archive://…";

    public string Heading => $"Now {current}; type a folder or a drive's URL";

    public string Location
    {
        get => _location;
        set
        {
            if (Set(ref _location, value))
            {
                Error = string.Empty;
            }
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    /// <summary>The URL to show, or null with the reason in <see cref="Error"/>.</summary>
    public Url? Validate()
    {
        var text = Location.Trim();
        if (text.Length == 0)
        {
            Error = "Type a folder or a URL.";
            return null;
        }
        if (!text.Contains("://", StringComparison.Ordinal))
        {
            var folder = Path.GetFullPath(Environment.ExpandEnvironmentVariables(text));
            if (!Directory.Exists(folder))
            {
                Error = $"There is no folder {folder}.";
                return null;
            }
            return new Url(folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar);
        }
        var url = new Url(text.EndsWith('/') ? text : text + "/");
        // A scheme the application does not know parses as a local path.
        if (url.ContainerType == ContainerType.FileSystem && !text.StartsWith(Container.FILE, StringComparison.OrdinalIgnoreCase))
        {
            Error = $"No drive serves {text}.";
            return null;
        }
        return url;
    }
}
