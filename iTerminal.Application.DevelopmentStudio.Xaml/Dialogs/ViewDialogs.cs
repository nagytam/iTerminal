using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Dialogs;

/// <summary>Specs or documentation. Its layout is in <c>OutlineDialog.xaml</c>.</summary>
public sealed partial class OutlineDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public OutlineDialog(IThemeService themeService, IServiceProvider services, OutlineModel model)
        : base(model.Title, themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public OutlineModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => List;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent is { KeyPressType: KeyPressType.Down, ConsoleKey: ConsoleKey.Enter } && ViewModel.Current is { Path: { } path } row)
        {
            await ShowDialogAsync(new EditorDialog(_theme, _services, path, row.Line));
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>Git worktrees. Its layout is in <c>WorktreesDialog.xaml</c>.</summary>
public sealed partial class WorktreesDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;
    private readonly Action<string> _open;

    public WorktreesDialog(IThemeService themeService, IServiceProvider services, WorktreesModel model, Action<string> open)
        : base("Worktrees", themeService)
    {
        _theme = themeService;
        _services = services;
        _open = open;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public WorktreesModel ViewModel { get; }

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
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && ViewModel.Current is { } row)
            {
                Close();
                _open(row.Worktree.WorktreePath);
                return true;
            }
            switch (key)
            {
                case 'a':
                    await ShowDialogAsync(new PromptDialog(_theme, _services, "Add a worktree", new PromptModel("Name"), ViewModel.Add));
                    return true;
                case 'd':
                    ViewModel.AskRemove();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>Copilot chat. Its layout is in <c>CopilotDialog.xaml</c>.</summary>
public sealed partial class CopilotDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public CopilotDialog(IThemeService themeService, IServiceProvider services, CopilotModel model)
        : base("Copilot", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public CopilotModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PromptBox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick((int)Transcript.ViewSize.Width, (int)Transcript.ViewSize.Height);
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
            {
                if (char.ToLowerInvariant(keyEvent.KeyChar) is var answer and ('y' or 'n'))
                {
                    ViewModel.Answer(answer == 'y');
                }
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Escape when ViewModel.IsBusy:
                    ViewModel.Stop();
                    return true;
                case ConsoleKey.Enter when ViewModel.WantsManager:
                    ViewModel.Prompt = string.Empty;
                    await OpenManagerAsync();
                    return true;
                case ConsoleKey.Enter:
                    ViewModel.Send();
                    return true;
                case ConsoleKey.F2:
                    await OpenManagerAsync();
                    return true;
                case ConsoleKey.PageUp:
                    ViewModel.Scroll(5);
                    return true;
                case ConsoleKey.PageDown:
                    ViewModel.Scroll(-5);
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>The skill and agent manager, over the chat; the chat's session is not affected by it.</summary>
    private Task OpenManagerAsync() => ShowDialogAsync(new CopilotManagerDialog(_theme, _services, new CopilotManagerModel(
        _services.GetRequiredService<ISettingsService>(),
        _services.GetRequiredService<CopilotSessionManager>())));
}
