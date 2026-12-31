using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>"Approve AI action?": Y approves, N or Esc refuses, and closing it any other way refuses too. Its layout is in <c>ApprovalDialog.xaml</c>.</summary>
public sealed partial class ApprovalDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Y", "Approve the displayed actions");
        yield return ("N/Esc", "Cancel without changes");
    }

    private readonly TaskCompletionSource<bool> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private bool _approved;
    private volatile bool _closing;

    /// <summary>True while the dialog is taking itself down and <see cref="Result"/> is about to be published.</summary>
    internal bool IsClosing => _closing;

    public ApprovalDialog(IThemeService themeService, IServiceProvider services, ApprovalModel model)
        : base("Approve AI action?", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ApprovalModel ViewModel { get; }

    /// <summary>True once Y is pressed; false when it is refused or closed.</summary>
    public Task<bool> Result => _result.Task;

    protected override iConsole.Controls.IControl? InitialFocus => ActionList;

    protected override Size? PreferredSize => Parent is null
        ? null
        : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(ViewModel.Actions.Count + 5, Parent.ViewSize.Height));

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (char.ToLowerInvariant(keyEvent.KeyChar))
            {
                case 'y':
                    _approved = true;
                    Close();
                    // A close that was vetoed leaves the question unanswered.
                    _approved = false;
                    return true;
                case 'n':
                    Close();
                    return true;
            }
            // Enter is not "yes": an action is approved only by the key that says so.
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override void Close()
    {
        if (!BeginClose()) return;
        _closing = true;
        try
        {
            base.Close();
        }
        finally
        {
            // Published only now that focus is back: the caller resumes at once and may open the next dialog, which
            // remembers whatever has the focus at that moment.
            _result.TrySetResult(_approved);
            _closing = false;
        }
    }
}
