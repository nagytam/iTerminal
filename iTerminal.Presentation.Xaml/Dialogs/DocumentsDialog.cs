using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Alt+F3: the document manager. Its layout is in <c>DocumentsDialog.xaml</c>.</summary>
public sealed partial class DocumentsDialog : XamlDialog
{
    private readonly Action<string> _show;

    public DocumentsDialog(IThemeService themeService, IServiceProvider services, DocumentsModel model, Action<string> show)
        : base("Documents", themeService)
    {
        ViewModel = model;
        _show = show;
        InitializeComponent(services, ViewModel);
    }

    public DocumentsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => QueryBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(130, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => DocumentsModel.KeyHints;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Escape when ViewModel.Query.Length > 0:
                    ViewModel.Clear();
                    return true;
                case ConsoleKey.Enter when ViewModel.Current is { } row:
                    Close();
                    _show(row.Entry.Path);
                    return true;
                case ConsoleKey.UpArrow:
                    ViewModel.Move(-1);
                    return true;
                case ConsoleKey.DownArrow:
                    ViewModel.Move(1);
                    return true;
                case ConsoleKey.R when keyEvent.Control:
                    ViewModel.Scan();
                    return true;
                case ConsoleKey.X when keyEvent.Control:
                    ViewModel.StopScan();
                    return true;
                case ConsoleKey.T when keyEvent.Control:
                    ViewModel.TogglePreview();
                    return true;
                case ConsoleKey.F6 when keyEvent.Shift && keyEvent.Alt:
                    ViewModel.ToggleSemantic();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
