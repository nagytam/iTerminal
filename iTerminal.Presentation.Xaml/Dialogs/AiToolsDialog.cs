using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>L in "Tools &amp; agents": every tool, turned on or off. Its layout is in <c>AiToolsDialog.xaml</c>.</summary>
public sealed partial class AiToolsDialog : XamlDialog
{
    public AiToolsDialog(IThemeService themeService, IServiceProvider services, AiToolsModel model)
        : base(UiText.Get("AiExt.ToolsTitle", "AI tools"), themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        HintLine.Text = UiText.Get("AiExt.ToolsKeys", "Space: on or off, for every AI model");
    }

    public AiToolsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => List;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Space", UiText.Get("AiExt.HintToggle", "Turn it on or off"));
    }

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
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.Spacebar)
        {
            ViewModel.Toggle();
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}
