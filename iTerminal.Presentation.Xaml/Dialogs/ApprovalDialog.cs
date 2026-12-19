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
                    _result.TrySetResult(true);
                    Close();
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
        _result.TrySetResult(false);
        base.Close();
    }
}
