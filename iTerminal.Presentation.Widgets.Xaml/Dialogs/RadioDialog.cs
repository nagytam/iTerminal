using iConsole.Commands;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Music;
using iTerminal.Presentation.Widgets.Model.Radio;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Online radio: the stations, a filter, a form to add or change one, and what is playing. Enter plays, Space pauses, S stops,
/// F marks a favourite, V and R show the favourites or the recent ones, N adds, E changes, D deletes after a y/n, / filters. Its layout
/// and bindings are in <c>RadioDialog.xaml</c>.
/// </summary>
public sealed partial class RadioDialog : XamlDialog
{
    private const int DialogWidth = 78;
    private const int DialogHeight = 22;

    private readonly List<ICommand> _listCommands = [];
    private RadioMode _shownMode = (RadioMode)(-1);
    private int _shownField = -1;
    private int _rowsWidth = -1;

    public RadioDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Radio.Title", "Online radio"), themeService)
    {
        ViewModel = new RadioModel(services.GetRequiredService<RadioStationStore>(), services.GetRequiredService<IMusicPlayerService>());
        Play = new PlayStationCommand(this, null);
        _listCommands.Add(new PausePlaybackCommand(this));
        _listCommands.Add(new StopRadioCommand(this));
        _listCommands.Add(new FavouriteStationCommand(this));
        _listCommands.Add(new StationViewCommand(this, ConsoleKey.V, recent: false));
        _listCommands.Add(new StationViewCommand(this, ConsoleKey.R, recent: true));
        _listCommands.Add(new StationFormCommand(this, ConsoleKey.N, change: false));
        _listCommands.Add(new StationFormCommand(this, ConsoleKey.Insert, change: false));
        _listCommands.Add(new StationFormCommand(this, ConsoleKey.E, change: true));
        _listCommands.Add(new StationFormCommand(this, ConsoleKey.F2, change: true));
        _listCommands.Add(new DeleteStationCommand(this, ConsoleKey.D));
        _listCommands.Add(new DeleteStationCommand(this, ConsoleKey.Delete));
        InitializeComponent(services, ViewModel);
    }

    public RadioModel ViewModel { get; }

    /// <summary>Enter on a station: the list's item command.</summary>
    public ICommand Play { get; }

    protected override Size? PreferredSize => Parent is null
        ? null
        : new Size(Math.Min(DialogWidth, Parent.ViewSize.Width), Math.Min(DialogHeight, Parent.ViewSize.Height));

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        foreach (var command in _listCommands)
        {
            AddCommand(command);
        }
    }

    /// <summary>The dialog opens on the whole list, with no form, filter or question left from before.</summary>
    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        ViewModel.Open();
    }

    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        _shownMode = (RadioMode)(-1);
        ApplyMode();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = (int)StationList.ViewSize.Width;
        if (width > 0 && width != _rowsWidth)
        {
            _rowsWidth = width;
            ViewModel.Width = width;
            ViewModel.Relayout();
        }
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

    /// <summary>The keys of the form, the filter and the question; false for the keys left to the commands and the focused control.</summary>
    private bool HandleModeKey(KeyEvent key)
    {
        var plain = !key.Control && !key.Alt;
        switch (ViewModel.Mode)
        {
            case RadioMode.ConfirmDelete:
                if (key.ConsoleKey == ConsoleKey.Escape)
                {
                    // Esc is the dialog's own: it drops the question as it closes.
                    ViewModel.Answer(false);
                    return false;
                }
                ViewModel.Answer(key.ConsoleKey == ConsoleKey.Y && plain);
                return true;
            case RadioMode.Form:
                switch (key.ConsoleKey)
                {
                    case ConsoleKey.Escape:
                        ViewModel.DiscardForm();
                        return true;
                    case ConsoleKey.Enter:
                        ViewModel.FormEnter();
                        return true;
                    case ConsoleKey.UpArrow:
                    case ConsoleKey.Tab when key.Shift:
                        ViewModel.MoveField(-1);
                        return true;
                    case ConsoleKey.DownArrow:
                    case ConsoleKey.Tab:
                        ViewModel.MoveField(1);
                        return true;
                }
                return false;
            case RadioMode.Filter:
                switch (key.ConsoleKey)
                {
                    case ConsoleKey.Escape:
                        ViewModel.EndFilter(keep: false);
                        return true;
                    case ConsoleKey.Enter:
                        ViewModel.EndFilter(keep: true);
                        return true;
                    case ConsoleKey.UpArrow:
                        ViewModel.Move(-1);
                        return true;
                    case ConsoleKey.DownArrow:
                        ViewModel.Move(1);
                        return true;
                }
                return false;
            default:
                // The slash is Shift+7 on some layouts, so it is read by its character.
                if (key.KeyChar == '/' && plain)
                {
                    ViewModel.BeginFilter();
                    return true;
                }
                // With a filter up, Esc first puts every station back; the next Esc closes the dialog.
                return key.ConsoleKey == ConsoleKey.Escape && plain && !key.Shift && ViewModel.ClearFilter();
        }
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.OnIdle();
    }

    /// <summary>When the mode or the form's field changed, lays the page out for it and puts the keyboard there.</summary>
    private void ApplyMode()
    {
        if (_shownMode == ViewModel.Mode && (ViewModel.Mode != RadioMode.Form || _shownField == ViewModel.Field))
        {
            return;
        }
        var modeChanged = _shownMode != ViewModel.Mode;
        _shownMode = ViewModel.Mode;
        _shownField = ViewModel.Field;
        if (modeChanged)
        {
            OnInitializeLayout();
        }
        switch (ViewModel.Mode)
        {
            case RadioMode.Form:
                (ViewModel.Field switch { 0 => NameBox, 1 => GenreBox, _ => UrlBox }).SetFocus();
                break;
            case RadioMode.Filter:
                FilterBox.SetFocus();
                break;
            default:
                StationList.SetFocus();
                break;
        }
        StateHasChanged();
    }
}
