using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Adds or changes one MCP server. Its layout is in <c>AiMcpServerDialog.xaml</c>.</summary>
public sealed partial class AiMcpServerDialog : FormXamlDialog
{
    public AiMcpServerDialog(IThemeService themeService, IServiceProvider services, AiMcpServerModel model)
        : base(UiText.Get("AiExt.ServerTitle", "MCP server"), themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        SecretNote.Text = UiText.Get("AiExt.SecretNote", "Do not put secrets in the arguments or the URL.");
    }

    public AiMcpServerModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => NameBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(13, Parent.ViewSize.Height));

    public override bool Accept() => ViewModel.Save();

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Tab is moved by hand: in a dialog over a dialog it does not reach the fields by itself.
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
        {
            iConsole.Controls.IControl[] fields = [TransportBox, NameBox, CommandBox, ArgumentsBox, FolderBox, UrlBox, TokenBox];
            int at = Array.FindIndex(fields, field => field.IsFocused);
            fields[(at + (keyEvent.Shift ? fields.Length - 1 : 1)) % fields.Length].SetFocus();
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}
