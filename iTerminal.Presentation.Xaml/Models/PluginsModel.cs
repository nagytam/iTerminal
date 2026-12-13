using iTerminal.Application.Services.Plugins;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One plug-in: a box that is ticked while it is loaded, its file name and what it is doing.</summary>
public sealed record PluginRow(PluginInfo Plugin)
{
    public override string ToString()
    {
        var box = Plugin.State is PluginState.Loaded or PluginState.Loading ? "[x]" : "[ ]";
        var state = Plugin.State switch
        {
            PluginState.Loaded => $"loaded, {Plugin.Viewers} viewer(s), {Plugin.Editors} editor(s)",
            PluginState.Loading => "loading…",
            PluginState.Unloading => "unloading…",
            PluginState.Failed => "failed",
            _ => "not loaded",
        };
        return $"{box} {Plugin.FileName,-30} {state}";
    }
}

/// <summary>
/// Tools > Plugin manager: the viewer (F3) and editor (F4) plug-ins of the plug-in folder. Space or Enter loads or unloads the highlighted
/// one, in the background; R reads the folder again. The rows follow the manager's state on the idle pass.
/// </summary>
public sealed class PluginsModel(IPluginManagerService plugins) : ObservableModel
{
    public const string Footer = "Space load/unload  R rescan  Esc close";

    private IReadOnlyList<PluginRow> _rows = [];
    private PluginRow? _current;
    private long _version = -1;
    private string _status = string.Empty;

    public IReadOnlyList<PluginRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public PluginRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                Describe();
            }
        }
    }

    /// <summary>The folder, or why the highlighted plug-in failed.</summary>
    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public string Folder => $"Folder: {plugins.Folder}";

    public void Rescan() => _ = plugins.RescanAsync();

    public void Toggle()
    {
        if (_current?.Plugin is not { } plugin)
        {
            return;
        }
        if (plugin.State is PluginState.Unloaded or PluginState.Failed)
        {
            _ = plugins.SetLoadedAsync(plugin.FileName, true);
        }
        else if (plugin.State == PluginState.Loaded)
        {
            _ = plugins.SetLoadedAsync(plugin.FileName, false);
        }
    }

    public void Tick()
    {
        // The version is read first: a change made while the rows are built makes the next pass build them again.
        var version = plugins.Version;
        if (version == _version)
        {
            return;
        }
        _version = version;
        var keep = _current?.Plugin.FileName;
        Rows = [.. plugins.Plugins.Select(plugin => new PluginRow(plugin))];
        _current = Rows.FirstOrDefault(row => row.Plugin.FileName == keep) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        Describe();
    }

    private void Describe() => Status = _current?.Plugin is { State: PluginState.Failed } failed
        ? failed.Error ?? $"{failed.FileName} holds no viewer or editor plug-in."
        : _rows.Count == 0 ? "No plug-ins yet. Copy a plug-in .dll into the folder, then press R." : $"{_rows.Count} plug-ins.";
}
