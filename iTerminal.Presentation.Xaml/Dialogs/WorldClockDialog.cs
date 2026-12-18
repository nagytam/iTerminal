using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Watch;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > World clock: the time here and in the zones added, the one under the cursor shown large. Enter in the entry box adds a zone;
/// on the list, V switches the face between digits and an analog dial, and Del removes a zone after a y. The times tick on the idle
/// passes. Its layout is in <c>WorldClockDialog.xaml</c>.
/// </summary>
public sealed partial class WorldClockDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", "Choose a zone");
        yield return ("V", "Switch the face: analog or digital");
        yield return ("Delete", "Remove the zone (asks first)");
        yield return ("Type", "Add a zone: type its name, then Enter");
    }

    public WorldClockDialog(IThemeService themeService, IServiceProvider services, WatchStore store, IDateTimeProviderService clock)
        : base("World clock", themeService)
    {
        ViewModel = new WorldClockModel(store, clock);
        ViewModel.Refresh();
        InitializeComponent(services, ViewModel);
    }

    public WorldClockModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ZoneList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(76, Parent.ViewSize.Width), Math.Min(26, Parent.ViewSize.Height));

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = (int)Math.Max(FaceBlock.ViewSize.Width, DialBlock.ViewSize.Width);
        var rows = (int)DialBlock.ViewSize.Height;
        if ((width > 0 && width != ViewModel.Width) || (rows > 0 && rows != ViewModel.DialRows))
        {
            ViewModel.Width = width > 0 ? width : ViewModel.Width;
            ViewModel.DialRows = rows > 0 ? rows : ViewModel.DialRows;
            ViewModel.Refresh();
        }
    }

    public override void OnIdle()
    {
        ViewModel.Refresh();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (EntryBox.IsFocused && plain && keyEvent.ConsoleKey == ConsoleKey.Enter)
        {
            ViewModel.Add();
            return true;
        }
        // The list's keys are the dialog's while the list has the keyboard, before the entry box, which types even unfocused.
        if (ZoneList.IsFocused && plain)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.V:
                    ViewModel.ToggleFace();
                    // The face's rows change: the panel lays the blocks out again.
                    OnInitializeLayout();
                    StateHasChanged();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskRemove();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
