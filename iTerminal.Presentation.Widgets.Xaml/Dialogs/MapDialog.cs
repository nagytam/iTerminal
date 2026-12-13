using iConsole.Commands;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Widgets.Services.Map;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Map: OpenStreetMap as text, full screen. The arrows pan, + and - zoom, / searches, M saves the centre, B lists the saved places,
/// O goes online or offline, D saves the view for offline use, F1 is the help. Its layout and bindings are in <c>MapDialog.xaml</c>; the
/// map is drawn by <see cref="Controls.MapCanvas"/>.
/// </summary>
public sealed partial class MapDialog : XamlDialog
{
    private readonly List<ICommand> _browseCommands = [];
    private MapMode _focusedMode = (MapMode)(-1);

    public MapDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Dialog.Map", "Map"), themeService)
    {
        ViewModel = new MapPageModel(
            services.GetRequiredService<IMapTileService>(),
            services.GetRequiredService<MapStore>(),
            services.GetRequiredService<IMapSearchService>());
        GoToPlace = new GoToPlaceCommand(this);
        foreach (var (key, shift, dx, dy) in new[]
        {
            (ConsoleKey.LeftArrow, false, -1, 0), (ConsoleKey.RightArrow, false, 1, 0), (ConsoleKey.UpArrow, false, 0, -1), (ConsoleKey.DownArrow, false, 0, 1),
            (ConsoleKey.LeftArrow, true, -1, 0), (ConsoleKey.RightArrow, true, 1, 0), (ConsoleKey.UpArrow, true, 0, -1), (ConsoleKey.DownArrow, true, 0, 1),
        })
        {
            _browseCommands.Add(new PanMapCommand(this, new Key(key, shift, false, false), dx, dy, shift));
        }
        foreach (var (key, delta) in new[]
        {
            (ConsoleKey.PageUp, 1), (ConsoleKey.Add, 1), (ConsoleKey.OemPlus, 1), (ConsoleKey.PageDown, -1), (ConsoleKey.Subtract, -1), (ConsoleKey.OemMinus, -1),
        })
        {
            _browseCommands.Add(new ZoomMapCommand(this, new Key(key, false, false, false), delta));
        }
        _browseCommands.Add(new HomeViewCommand(this));
        _browseCommands.Add(new MapHelpCommand(this));
        foreach (var key in new[] { new Key(ConsoleKey.F2, false, false, false), new Key(ConsoleKey.B, false, false, false) })
        {
            _browseCommands.Add(new SavedPlacesCommand(this, key));
        }
        foreach (var key in new[] { new Key(ConsoleKey.F5, false, false, false), new Key(ConsoleKey.R, false, false, false) })
        {
            _browseCommands.Add(new RetryTilesCommand(this, key));
        }
        foreach (var key in new[]
        {
            new Key(ConsoleKey.F6, false, false, false), new Key(ConsoleKey.G, false, false, false), new Key(ConsoleKey.Divide, false, false, false),
            new Key(ConsoleKey.Oem2, false, false, false), new Key(ConsoleKey.F, false, false, true),
        })
        {
            _browseCommands.Add(new BeginMapSearchCommand(this, key));
        }
        foreach (var key in new[] { new Key(ConsoleKey.M, false, false, false), new Key(ConsoleKey.D, false, false, true) })
        {
            _browseCommands.Add(new SaveMapPlaceCommand(this, key));
        }
        _browseCommands.Add(new ToggleMapOnlineCommand(this));
        _browseCommands.Add(new SaveMapOfflineCommand(this));
        InitializeComponent(services, ViewModel);
    }

    public MapPageModel ViewModel { get; }

    /// <summary>Enter on a place: the list's item command.</summary>
    public ICommand GoToPlace { get; }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        foreach (var command in _browseCommands)
        {
            AddCommand(command);
        }
    }

    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        ApplyMode();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        ViewModel.Width = Math.Max(1, (int)HeaderLine.ViewSize.Width);
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var handled = HandleModeKey(keyEvent) || await base.HandleKeyEventAsync(keyEvent);
        ApplyMode();
        return handled;
    }

    /// <summary>The keys of the mode on screen; false for a key it leaves to the commands and the focused control.</summary>
    private bool HandleModeKey(KeyEvent key)
    {
        if (ViewModel.IsConfirming)
        {
            // The y/n on the status line takes the next key, whatever it is.
            ViewModel.Answer(key.ConsoleKey == ConsoleKey.Y && !key.Control && !key.Alt);
            return true;
        }
        switch (ViewModel.Mode)
        {
            case MapMode.Help:
                if (key.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
                {
                    return false;
                }
                ViewModel.Back();
                return true;
            case MapMode.Search:
                if (key.ConsoleKey == ConsoleKey.Escape)
                {
                    ViewModel.Back();
                    return true;
                }
                if (key.ConsoleKey == ConsoleKey.Enter)
                {
                    ViewModel.Search();
                    return true;
                }
                return false;
            case MapMode.List:
                if (key.ConsoleKey == ConsoleKey.Escape)
                {
                    ViewModel.Back();
                    return true;
                }
                if (key.ConsoleKey == ConsoleKey.Delete)
                {
                    ViewModel.AskRemove();
                    return true;
                }
                return false;
            default:
                if (key.ConsoleKey == ConsoleKey.Escape && !key.Control && !key.Alt)
                {
                    // A message goes first; Esc on a clean status line closes the map.
                    if (!ViewModel.ClearStatus())
                    {
                        Close();
                    }
                    return true;
                }
                // The characters with no key of their own on every layout: + and = zoom in, - and _ out, / searches.
                switch (key.KeyChar)
                {
                    case '+' or '=':
                        ViewModel.Zoom(1);
                        return true;
                    case '-' or '_':
                        ViewModel.Zoom(-1);
                        return true;
                    case '/':
                        ViewModel.BeginSearch();
                        return true;
                }
                return false;
        }
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.OnIdle();
        if (Title != ViewModel.Title)
        {
            Title = ViewModel.Title;
            StateHasChanged();
        }
        if (ViewModel.TakeTilesChanged())
        {
            Canvas.Redraw();
        }
        ApplyMode();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    /// <summary>When the mode changed, lays the page out for it and puts the keyboard in its control.</summary>
    private void ApplyMode()
    {
        if (_focusedMode == ViewModel.Mode)
        {
            return;
        }
        _focusedMode = ViewModel.Mode;
        OnInitializeLayout();
        switch (ViewModel.Mode)
        {
            case MapMode.Search:
                QueryBox.SetFocus();
                break;
            case MapMode.List:
                PlaceList.SetFocus();
                break;
            case MapMode.Help:
                HelpView.SetFocus();
                break;
            default:
                Canvas.SetFocus();
                break;
        }
        StateHasChanged();
    }
}
