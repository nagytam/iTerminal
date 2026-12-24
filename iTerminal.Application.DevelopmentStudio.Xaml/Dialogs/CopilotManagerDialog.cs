using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.DevelopmentStudio.Copilot.Catalog;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Dialogs;

/// <summary>
/// The skills and custom agents of the Copilot settings. Its layout is in <c>CopilotManagerDialog.xaml</c>. Enter opens a file in the
/// editor (its template, its checks and Ctrl+S are the editor's own); the list reads the folders again when the editor closes.
/// </summary>
public sealed partial class CopilotManagerDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public CopilotManagerDialog(IThemeService themeService, IServiceProvider services, CopilotManagerModel model)
        : base("Skills and agents", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public CopilotManagerModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => List;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            var key = char.ToLowerInvariant(keyEvent.KeyChar);
            if (ViewModel.IsAsking)
            {
                if (key is 'y' or 'n')
                {
                    ViewModel.Answer(key == 'y');
                }
                return true;
            }

            if (keyEvent.ConsoleKey == ConsoleKey.Enter && ViewModel.Current is { } opened)
            {
                await EditAsync(opened.Path);
                return true;
            }

            if (keyEvent.ConsoleKey == ConsoleKey.Delete)
            {
                ViewModel.AskDelete();
                return true;
            }

            if (keyEvent.ConsoleKey == ConsoleKey.Spacebar)
            {
                ViewModel.Toggle();
                return true;
            }

            switch (key)
            {
                case 'n':
                    await CreateAsync(CopilotDefinitionKind.Skill);
                    return true;
                case 'a':
                    await CreateAsync(CopilotDefinitionKind.Agent);
                    return true;
                case 'r':
                    ViewModel.Refresh();
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>Asks for a name, creates the file from its template, and opens it in the editor.</summary>
    private async Task CreateAsync(CopilotDefinitionKind kind)
    {
        string? name = null;
        await ShowDialogAsync(new PromptDialog(_theme, _services, kind == CopilotDefinitionKind.Skill ? "New skill" : "New agent", new PromptModel("Name"), value => name = value));
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        CopilotCreation created = await ViewModel.CreateAsync(kind, name);
        ViewModel.Say(created.Message);
        if (created.Path is { } path)
        {
            await EditAsync(path);
        }
    }

    private async Task EditAsync(string path)
    {
        await ShowDialogAsync(new EditorDialog(_theme, _services, path));
        ViewModel.Refresh();
    }
}
