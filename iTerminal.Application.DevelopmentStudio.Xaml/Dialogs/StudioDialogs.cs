using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Dotnet;
using iTerminal.Application.Services.Sdk;
using iTerminal.Domain.Model.Dotnet;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Dialogs;

/// <summary>The Development studio. Its layout is in <c>StudioDialog.xaml</c>.</summary>
public sealed partial class StudioDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public StudioDialog(IThemeService themeService, IServiceProvider services, StudioModel model)
        : base("Development studio", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        OutputView.CanFocus = true;
    }

    public StudioModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ProjectList;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    private (int Percent, bool Beside, bool Last) _layout = (0, false, false);
    private bool _listsLast;

    public override void OnIdle()
    {
        // The panes follow the layout setting, which the settings page can also restore.
        var wanted = (ViewModel.OutputPercent, ViewModel.IsOutputBeside, ViewModel.AreListsLast);
        if (wanted != _layout && OutputView.Parent is iConsole.Controls.StackPanel panel)
        {
            _layout = wanted;
            panel.Orientation = wanted.IsOutputBeside ? iConsole.Data.Orientation.Horizontal : iConsole.Data.Orientation.Vertical;
            panel.SetRule(ListsRow, iConsole.Layouts.SizeRule.Fill(100 - wanted.OutputPercent));
            panel.SetRule(OutputView, iConsole.Layouts.SizeRule.Fill(wanted.OutputPercent));
            if (wanted.AreListsLast != _listsLast)
            {
                _listsLast = wanted.AreListsLast;
                // The panel draws its children in the order they were added, so the one that goes second is added again.
                var moved = _listsLast ? (iConsole.Controls.IControl)ListsRow : OutputView;
                var rule = iConsole.Layouts.SizeRule.Fill(_listsLast ? 100 - wanted.OutputPercent : wanted.OutputPercent);
                var focused = ProjectList.IsFocused ? ProjectList : (iConsole.Controls.IControl)FileList;
                panel.Remove(moved);
                panel.Add(moved, rule);
                focused.SetFocus();
            }
            panel.OnInitializeLayout();
        }
        ViewModel.Tick((int)OutputView.ViewSize.Height);
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    /// <summary>Opens the debugger on a project, with the given file shown first.</summary>
    private Task OpenDebuggerAsync(DevelopmentProject project, string sourcePath) =>
        ShowDialogAsync(new DebugDialog(_theme, _services, new DebugModel(project, ViewModel.ToolchainFor(project),
            _services.GetRequiredService<IDevelopmentProcessRunner>(), _services.GetRequiredService<BreakpointStore>(),
            _services.GetRequiredService<IDebugSessionStarter>(), sourcePath)));

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Keys a list declines are offered to every control, and an unfocused TextBox still edits its text on them.
        FolderBox.IsReadOnly = !FolderBox.IsFocused;
        // Ctrl+F5 runs the Startup project without the debugger; it is the one Control key this dialog takes.
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.F5)
        {
            ViewModel.RunWithoutDebugging();
            return true;
        }
        if (TabCycle(keyEvent))
        {
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.IsBusy)
            {
                ViewModel.Cancel();
                return true;
            }
            if (FolderBox.IsFocused)
            {
                if (keyEvent.ConsoleKey == ConsoleKey.Enter)
                {
                    ViewModel.Scan();
                    ProjectList.SetFocus();
                    return true;
                }
            }
            else if (await HandleListKeyAsync(keyEvent))
            {
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private bool TabCycle(KeyEvent key)
    {
        if (key.KeyPressType != KeyPressType.Down || key.ConsoleKey != ConsoleKey.Tab || key.Control || key.Alt)
        {
            return false;
        }
        iConsole.Controls.IControl[] fields = [FolderBox, ProjectList, FileList];
        var at = Array.FindIndex(fields, field => field.IsFocused);
        fields[at < 0 ? 1 : (at + (key.Shift ? fields.Length - 1 : 1)) % fields.Length].SetFocus();
        return true;
    }

    private async Task<bool> HandleListKeyAsync(KeyEvent key)
    {
        switch (key.ConsoleKey)
        {
            case ConsoleKey.Enter when ViewModel.File is { } file && FileList.IsFocused:
                await ShowDialogAsync(new EditorDialog(_theme, _services, file.Path));
                ViewModel.Check(file.Path, saved: true);
                return true;
            case ConsoleKey.Enter:
                FileList.SetFocus();
                return true;
            case ConsoleKey.F5 when !key.Shift:
                if (ViewModel.RunTarget is { } debugged)
                {
                    await OpenDebuggerAsync(debugged, ViewModel.DebugSource(debugged));
                }
                return true;
            case ConsoleKey.F9:
                ViewModel.MoveLists();
                return true;
            case ConsoleKey.F8:
                ViewModel.MoveOutput();
                return true;
            case ConsoleKey.Add or ConsoleKey.OemPlus:
                ViewModel.ResizeOutput(10);
                return true;
            case ConsoleKey.Subtract or ConsoleKey.OemMinus:
                ViewModel.ResizeOutput(-10);
                return true;
            case ConsoleKey.PageUp:
                ViewModel.Scroll(5);
                return true;
            case ConsoleKey.PageDown:
                ViewModel.Scroll(-5);
                return true;
        }
        switch (char.ToLowerInvariant(key.KeyChar))
        {
            case 'b':
                ViewModel.Build();
                return true;
            case 'r':
                ViewModel.RunProject();
                return true;
            case 't':
                ViewModel.Test();
                return true;
            case 'l':
                ViewModel.ListTests();
                return true;
            case 'c':
                ViewModel.Clean();
                return true;
            case 'g':
                ViewModel.ToggleConfiguration();
                return true;
            case 'a':
                ViewModel.Analyze();
                return true;
            case 'v':
                ViewModel.Coverage();
                return true;
            case 'p':
                ViewModel.Profile();
                return true;
            case 'e':
                await ShowDialogAsync(new ErrorsDialog(_theme, _services, new ErrorsModel(ViewModel.Errors)));
                return true;
            case 'f':
                await ShowDialogAsync(new OutlineDialog(_theme, _services, OutlineModel.Specs(ViewModel.ScanFolder)));
                return true;
            case 'x':
                await ShowDialogAsync(new OutlineDialog(_theme, _services, OutlineModel.Documents(ViewModel.DocumentedProjects())));
                return true;
            case 'w':
                await ShowDialogAsync(new WorktreesDialog(_theme, _services,
                    new WorktreesModel(_services.GetRequiredService<IGitWorktreeService>(), ViewModel.ScanFolder), ViewModel.Open));
                return true;
            case 'i':
                await ShowDialogAsync(new CopilotDialog(_theme, _services,
                    new CopilotModel(_services.GetRequiredService<CopilotSessionManager>(), _services.GetRequiredService<IDevelopmentProcessRunner>(), ViewModel.ScanFolder)));
                return true;
            // The file list of a project is read in the background, a moment after the project shows; d opens the debugger on the
            // file the program starts in until then, as F5 does, rather than dropping the key.
            case 'd' when ViewModel.Project?.Project is { } debugged:
                await OpenDebuggerAsync(debugged, ViewModel.DebugSource(debugged));
                return true;
            case 'm':
                ViewModel.ToggleStartup();
                return true;
            case 'o':
                await ShowDialogAsync(new OpenSolutionDialog(_theme, _services, new OpenSolutionModel(ViewModel.ScanFolder), ViewModel.Open));
                return true;
            case 's':
                await ShowDialogAsync(new StudioSettingsDialog(_theme, _services, new StudioSettingsModel(
                    _services.GetRequiredService<ISettingsService>(), () => DotnetSdk.Merge(
                        _services.GetRequiredService<IDotnetSolutionService>().ListSdks()
                            .Concat(_services.GetRequiredService<ISdkManager>().InstalledDotNetSdks())))));
                return true;
            case 'n' when ViewModel.Project?.Project is { } project:
                await ShowDialogAsync(new NuGetDialog(_theme, _services,
                    new NuGetModel(_services.GetRequiredService<INuGetPackageService>(), project.Path)));
                return true;
            case 'k':
                await ShowDialogAsync(new SdkDialog(_theme, _services, new SdkModel(_services.GetRequiredService<ISdkManager>())));
                return true;
            default:
                return false;
        }
    }
}

/// <summary>The debugger of one project. Its layout is in <c>DebugDialog.xaml</c>.</summary>
public sealed partial class DebugDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public DebugDialog(IThemeService themeService, IServiceProvider services, DebugModel model)
        : base("Debugger", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public DebugModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => SourceList;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick((int)OutputView.ViewSize.Height);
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
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.F5 when keyEvent.Shift:
                    ViewModel.Stop();
                    return true;
                case ConsoleKey.F5:
                    ViewModel.Go();
                    return true;
                case ConsoleKey.F9:
                    ViewModel.ToggleBreakpoint();
                    return true;
                case ConsoleKey.F10:
                    ViewModel.StepOver();
                    return true;
                case ConsoleKey.F11 when keyEvent.Shift:
                    ViewModel.StepOut();
                    return true;
                case ConsoleKey.F11:
                    ViewModel.StepInto();
                    return true;
            }
            if (char.ToLowerInvariant(keyEvent.KeyChar) == 'w')
            {
                await ShowDialogAsync(new PromptDialog(_theme, _services, "Watch", new PromptModel("Expression"), ViewModel.Watch));
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>The errors and warnings. Its layout is in <c>ErrorsDialog.xaml</c>.</summary>
public sealed partial class ErrorsDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public ErrorsDialog(IThemeService themeService, IServiceProvider services, ErrorsModel model)
        : base("Error list", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ErrorsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => List;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent is { KeyPressType: KeyPressType.Down, ConsoleKey: ConsoleKey.Enter } && ViewModel.Current is { } row && File.Exists(row.Path))
        {
            await ShowDialogAsync(new EditorDialog(_theme, _services, row.Path, row.Diagnostic.Line));
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>Open solution. Its layout is in <c>OpenSolutionDialog.xaml</c>.</summary>
public sealed partial class OpenSolutionDialog : XamlDialog
{
    private readonly Action<string> _chosen;

    public OpenSolutionDialog(IThemeService themeService, IServiceProvider services, OpenSolutionModel model, Action<string> chosen)
        : base("Open solution", themeService)
    {
        _chosen = chosen;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public OpenSolutionModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => List;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Backspace)
            {
                ViewModel.Up();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && ViewModel.Current is { } row)
            {
                if (row.IsFolder)
                {
                    ViewModel.Open(row.Path);
                }
                else
                {
                    Close();
                    _chosen(row.Path);
                }
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>The studio's settings. Its layout is in <c>StudioSettingsDialog.xaml</c>.</summary>
public sealed partial class StudioSettingsDialog : XamlDialog
{
    public StudioSettingsDialog(IThemeService themeService, IServiceProvider services, StudioSettingsModel model)
        : base("Development studio settings", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public StudioSettingsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => SdkBox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (iTerminal.Presentation.Xaml.Dialogs.TabCycle.Handle(keyEvent, SdkBox, ConfigurationBox, SbomBox, ExplorerBox, OutputBox, AutoBuildBox))
        {
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.F5:
                    ViewModel.RestoreLayout();
                    return true;
                case ConsoleKey.F6:
                    ViewModel.ForgetDurations();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>The NuGet manager. Its layout is in <c>NuGetDialog.xaml</c>.</summary>
public sealed partial class NuGetDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public NuGetDialog(IThemeService themeService, IServiceProvider services, NuGetModel model)
        : base("NuGet packages", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public NuGetModel ViewModel { get; }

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
            switch (key)
            {
                case 'a':
                    await ShowDialogAsync(new PromptDialog(_theme, _services, "Add a package", new PromptModel("Package id, optionally a version"), ViewModel.Add));
                    return true;
                case 'u':
                    ViewModel.Update();
                    return true;
                case 'd':
                    ViewModel.AskRemove();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>The SDK manager. Its layout is in <c>SdkDialog.xaml</c>.</summary>
public sealed partial class SdkDialog : XamlDialog
{
    public SdkDialog(IThemeService themeService, IServiceProvider services, SdkModel model)
        : base("SDK manager", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public SdkModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => List;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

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
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                ViewModel.AskInstall();
                return true;
            }
            if (key is 'j' or 'n')
            {
                ViewModel.Show(key == 'j' ? SdkKind.Jdk : SdkKind.DotNet);
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
