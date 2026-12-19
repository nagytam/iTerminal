using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Asks for one line of text; Enter hands it over, Esc does not. Its layout is in <c>PromptDialog.xaml</c>.</summary>
public sealed partial class PromptDialog : FormXamlDialog
{
    private readonly Action<string> _accept;

    public PromptDialog(IThemeService themeService, IServiceProvider services, string title, PromptModel model, Action<string> accept)
        : base(title, themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public PromptModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => Input;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(6, Parent.ViewSize.Height));

    public override bool Accept()
    {
        _accept(ViewModel.Text);
        return true;
    }
}
