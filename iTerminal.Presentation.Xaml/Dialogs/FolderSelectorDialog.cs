using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+F1: the folder selector. Its layout is in <c>FolderSelectorDialog.xaml</c>.</summary>
public sealed partial class FolderSelectorDialog : XamlDialog
{
    private readonly Action<Url> _go;

    public FolderSelectorDialog(IThemeService themeService, IServiceProvider services, FolderSelectorModel model, Action<Url> go)
        : base("Folder selector", themeService)
    {
        ViewModel = model;
        _go = go;
        InitializeComponent(services, ViewModel);
    }

    public FolderSelectorModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PlaceList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            // In the box the arrows move the text cursor, so there the pages take Ctrl.
            var pages = keyEvent.Control || !PathBox.IsFocused;
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow or ConsoleKey.RightArrow when pages:
                    ViewModel.Switch(keyEvent.ConsoleKey == ConsoleKey.LeftArrow ? -1 : 1);
                    if (ViewModel.IsPathPage)
                    {
                        PathBox.SetFocus();
                        PathBox.SelectAll();
                    }
                    else
                    {
                        PlaceList.SetFocus();
                    }
                    return true;
                case ConsoleKey.Enter:
                    if (ViewModel.Validate() is { } url)
                    {
                        Close();
                        _go(url);
                    }
                    return true;
                case ConsoleKey.Insert when !PathBox.IsFocused:
                    ViewModel.AddFavourite();
                    return true;
                case ConsoleKey.Delete when !PathBox.IsFocused:
                    ViewModel.AskRemove();
                    return true;
                case ConsoleKey.Spacebar when !PathBox.IsFocused:
                    ViewModel.Expand();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
