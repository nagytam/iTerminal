using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Application.Services.Plugins;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools > Plugin manager: the plug-ins in the plug-in folder, loaded and unloaded by their check boxes. Its layout is in <c>PluginsDialog.xaml</c>.</summary>
public sealed partial class PluginsDialog : XamlDialog
{
    private const int ListRows = 10;
    private const int DetailRows = 2;
    private const int DialogWidth = 76;

    private readonly IPluginManagerService _plugins;
    private IReadOnlyList<PluginInfo> _shown = [];
    private long _shownVersion = -1;

    public PluginsDialog(IThemeService themeService, IServiceProvider services, IPluginManagerService plugins)
        : base(UiText.Get("Plugins.Title", "Plugin manager"), themeService)
    {
        _plugins = plugins;
        InitializeComponent(services);
        List.ValueChanged += OnCheckedChanged;
        List.Activated += (_, index) =>
        {
            if (index >= 0 && index < List.Items.Count)
            {
                List.SetChecked(index, !List.Items[index].Checked);
            }
        };
        Load();
    }

    protected override IControl? InitialFocus => List;

    protected override Size? PreferredSize => new Size(DialogWidth, ListRows + DetailRows + 3);


    public IReadOnlyList<PluginInfo> Shown => _shown;

    public void Load()
    {
        _ = _plugins.RescanAsync();
        RebuildRows();
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        RebuildRows();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Surface.Place(List, 2, 1, DialogWidth - 4, ListRows);
        Surface.Place(Details, 2, ListRows + 2, DialogWidth - 4, DetailRows);
        UpdateDetails();
    }


    public override void OnIdle()
    {
        base.OnIdle();
        if (_plugins.Version != _shownVersion)
        {
            RebuildRows();
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("R", UiText.Get("Plugins.Hint.Rescan", "Rescan the plug-in folder"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        bool isHandled = await base.HandleKeyEventAsync(keyEvent);
        if (isHandled)
        {
            return true;
        }

        if (!keyEvent.Alt && !keyEvent.Control && keyEvent.ConsoleKey == ConsoleKey.R)
        {
            _ = _plugins.RescanAsync();
            return true;
        }

        return false;
    }

    private void OnCheckedChanged(object? sender, EventArgs e)
    {
        for (int row = 0; row < _shown.Count && row < List.Items.Count; row++)
        {
            PluginInfo plugin = _shown[row];
            bool wanted = List.Items[row].Checked;
            if (wanted && plugin.State is PluginState.Unloaded or PluginState.Failed)
            {
                _ = _plugins.SetLoadedAsync(plugin.FileName, true);
            }
            else if (!wanted && plugin.State == PluginState.Loaded)
            {
                _ = _plugins.SetLoadedAsync(plugin.FileName, false);
            }
        }

        // Safe here: CheckList raises this only after it has finished changing its items.
        RebuildRows();
    }

    private void RebuildRows()
    {
        // Read the version first: a change made while the list is built makes the next idle pass build it again.
        _shownVersion = _plugins.Version;
        _shown = _plugins.Plugins;

        List<string> texts = [];
        List<string> checkedTexts = [];
        foreach (PluginInfo plugin in _shown)
        {
            string text = $"{plugin.FileName,-30} {StatusText(plugin)}";
            texts.Add(text);
            if (plugin.State is PluginState.Loaded or PluginState.Loading)
            {
                checkedTexts.Add(text);
            }
        }

        List.EmptyText = string.Format(
            UiText.Get("Plugins.Empty", "No plug-ins in {0}. Copy a plug-in .dll there, then press R."),
            _plugins.Folder);
        List.SetItems(texts, checkedTexts);
        UpdateDetails();
        StateHasChanged();
    }

    private static string StatusText(PluginInfo plugin) => plugin.State switch
    {
        PluginState.Loaded => string.Format(UiText.Get("Plugins.Status.Loaded", "loaded, {0} viewer(s), {1} editor(s)"), plugin.Viewers, plugin.Editors),
        PluginState.Loading => UiText.Get("Plugins.Status.Loading", "loading…"),
        PluginState.Unloading => UiText.Get("Plugins.Status.Unloading", "unloading…"),
        PluginState.Failed => UiText.Get("Plugins.Status.Failed", "failed"),
        _ => UiText.Get("Plugins.Status.Unloaded", "not loaded"),
    };

    private void UpdateDetails()
    {
        List<InfoLines.Line> lines =
        [
            new(string.Format(UiText.Get("Plugins.Folder", "Folder: {0}"), _plugins.Folder)),
        ];

        if (List.CursorIndex < _shown.Count && _shown[List.CursorIndex] is { State: PluginState.Failed } failed)
        {
            // A failure with no error text means the file held no viewer or editor.
            string reason = failed.Error ?? string.Format(UiText.Get("Plugins.Error.NoHandlers", "{0} holds no viewer or editor plug-in."), failed.FileName);
            lines.Add(new(reason, Color.Red));
        }

        Details.Lines = lines;
    }
}
