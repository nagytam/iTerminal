using iConsole.Commands;
using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools on the menu bar: the installed tools (the widgets) in a list; Enter opens the one under the cursor. Its layout is in <c>ToolsDialog.xaml</c>.</summary>
public sealed partial class ToolsDialog : XamlDialog
{
    public ToolsDialog(IThemeService themeService, IServiceProvider services, iConsole.Controls.IControl screen)
        : base("Tools", themeService)
    {
        ViewModel = new ToolsModel(services.GetServices<IXamlTool>());
        Launch = new LaunchToolCommand(this, screen, services);
        InitializeComponent(services, ViewModel);
    }

    public ToolsModel ViewModel { get; }

    /// <summary>Enter on a row: closes the list and opens the tool over the screen.</summary>
    public ICommand Launch { get; }

    protected override Size? PreferredSize => new Size(64, 12);

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        ToolList.SetFocus();
    }
}
