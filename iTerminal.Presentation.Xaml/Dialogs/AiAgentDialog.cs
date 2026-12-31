using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Adds or changes one agent. Its layout is in <c>AiAgentDialog.xaml</c>.</summary>
public sealed partial class AiAgentDialog : FormXamlDialog
{
    public AiAgentDialog(IThemeService themeService, IServiceProvider services, AiAgentModel model)
        : base(UiText.Get("AiExt.AgentTitle", "Agent"), themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Note.Text = UiText.Get("AiExt.AgentNote", "Subagents: agent names, separated by commas.");
    }

    public AiAgentModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => NameBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(10, Parent.ViewSize.Height));

    public override bool Accept() => ViewModel.Save();

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Tab is moved by hand: in a dialog over a dialog it does not reach the fields by itself.
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
        {
            iConsole.Controls.IControl[] fields = [NameBox, DescriptionBox, InstructionsBox, SubagentsBox];
            int at = Array.FindIndex(fields, field => field.IsFocused);
            fields[(at + (keyEvent.Shift ? fields.Length - 1 : 1)) % fields.Length].SetFocus();
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}
