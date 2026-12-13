using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Duplicates;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+F6: the duplicate files under the active panel's folder. The deletion runs on a background task through the delegate the
/// command gives, and the list is redrawn without what went. Its layout is in <c>DuplicatesDialog.xaml</c>.
/// </summary>
public sealed partial class DuplicatesDialog : XamlDialog
{
    private readonly Func<IReadOnlyList<string>, Task<IReadOnlySet<string>>> _delete;
    private readonly Action<string> _goTo;
    private Task<IReadOnlySet<string>>? _deleting;

    public DuplicatesDialog(IThemeService themeService, IServiceProvider services, IDuplicateFinderService service, string folder,
        Func<IReadOnlyList<string>, Task<IReadOnlySet<string>>> delete, Action<string> goTo)
        : base("Find duplicate files", themeService)
    {
        _delete = delete;
        _goTo = goTo;
        ViewModel = new DuplicatesModel(service, folder);
        InitializeComponent(services, ViewModel);
        ViewModel.Start();
    }

    public DuplicatesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => RowList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 9 / 10, Parent.ViewSize.Height * 9 / 10);

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (_deleting is { IsCompleted: true } deleting)
        {
            _deleting = null;
            ViewModel.Removed(deleting.IsCompletedSuccessfully ? deleting.Result : new HashSet<string>());
        }
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Cancel();
        base.Close();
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
            if (ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y') is { } paths)
            {
                _deleting = Task.Run(() => _delete(paths));
            }
            return true;
        }
        if (plain && keyEvent.ConsoleKey == ConsoleKey.R)
        {
            ViewModel.Start();
            return true;
        }
        if (plain && ViewModel.IsComplete && _deleting is null)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar:
                case ConsoleKey.Insert:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.A:
                    ViewModel.MarkAllButOne(keepOldest: true);
                    return true;
                case ConsoleKey.N:
                    ViewModel.MarkAllButOne(keepOldest: false);
                    return true;
                case ConsoleKey.U:
                    ViewModel.ClearMarks();
                    return true;
                case ConsoleKey.Delete:
                case ConsoleKey.F8:
                    ViewModel.AskDelete();
                    return true;
                case ConsoleKey.G:
                case ConsoleKey.Enter:
                    if (ViewModel.Current?.File is { } file)
                    {
                        Close();
                        _goTo(file.Path);
                    }
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
