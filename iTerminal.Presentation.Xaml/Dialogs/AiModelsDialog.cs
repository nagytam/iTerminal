using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+F2: the AI models. Its layout is in <c>AiModelsDialog.xaml</c>, and the key hints list the keys it answers.</summary>
public sealed partial class AiModelsDialog : XamlDialog
{
    private readonly IServiceProvider _services;

    public AiModelsDialog(IThemeService themeService, IServiceProvider services, AiModelsModel model)
        : base("AI manager", themeService)
    {
        ViewModel = model;
        _services = services;
        InitializeComponent(services, ViewModel);
        ActivateButton.Title = "Activate";
        ActivateButton.Command = new DialogButtonCommand("Activate", () => { ViewModel.Activate(); return Task.CompletedTask; });
        DownloadButton.Title = "Download";
        DownloadButton.Command = new DialogButtonCommand("Download", RequestDownloadAsync);
        DeleteButton.Title = "Delete";
        DeleteButton.Command = new DialogButtonCommand("Delete", () => { ViewModel.AskDelete(); return Task.CompletedTask; });
        LoadButton.Title = "Load";
        LoadButton.Command = new DialogButtonCommand("Load", () => { ViewModel.SetLoaded(true); return Task.CompletedTask; });
        UnloadButton.Title = "Unload";
        UnloadButton.Command = new DialogButtonCommand("Unload", () => { ViewModel.SetLoaded(false); return Task.CompletedTask; });
        ExtensionsButton.Title = UiText.Get("AiExt.Title", "Tools & agents");
        ExtensionsButton.Command = new DialogButtonCommand("Extensions", ShowExtensionsAsync);
        CloseButton.Title = "Close";
        CloseButton.Command = new DialogButtonCommand("Close", () => { Close(); return Task.CompletedTask; });
    }

    public AiModelsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ModelList;

    /// <summary>Four fifths of the screen, centred.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter / A", "Use this model");
        yield return ("I", "Install and start");
        yield return ("D", "Download");
        yield return ("Del", "Delete");
        yield return ("L", "Load");
        yield return ("U", "Unload");
        yield return ("F5", "Refresh");
        yield return ("M", UiText.Get("AiExt.Title", "Tools & agents"));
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

    private Task ShowExtensionsAsync() =>
        ShowDialogAsync(new AiExtensionsDialog(ThemeService, _services, new AiExtensionsModel(
            _services.GetRequiredService<iTerminal.Application.AI.IAiExtensionsStore>(),
            _services.GetRequiredService<iTerminal.Application.AI.IAiExtensions>())));

    /// <summary>
    /// D downloads the highlighted model when it is one the source offers and does not hold; otherwise asks for the
    /// name of a model to download, and downloads it when the prompt is answered.
    /// </summary>
    private async Task RequestDownloadAsync()
    {
        if (ViewModel.Current is null)
        {
            ViewModel.Say(UiText.Get("AiManager.NoneSelected", "No model is selected."));
            return;
        }
        if (ViewModel.HighlightedDownload() is { } name)
        {
            ViewModel.StartDownload(name);
            return;
        }
        await ShowDialogAsync(new PromptDialog(ThemeService, _services, UiText.Get("Prompt.Title", "Prompt"),
            new PromptModel(UiText.Get("AiManager.DownloadQuestion", "Model to download, e.g. llama3.2"), string.Empty), ViewModel.StartDownload));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter or ConsoleKey.A:
                    ViewModel.Activate();
                    return true;
                case ConsoleKey.I:
                    ViewModel.Install();
                    return true;
                case ConsoleKey.D:
                    await RequestDownloadAsync();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
                case ConsoleKey.L:
                    ViewModel.SetLoaded(true);
                    return true;
                case ConsoleKey.U:
                    ViewModel.SetLoaded(false);
                    return true;
                case ConsoleKey.M:
                    await ShowExtensionsAsync();
                    return true;
                case ConsoleKey.F5:
                    ViewModel.Read();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
