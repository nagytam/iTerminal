using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+F2: the AI models. Its layout is in <c>AiModelsDialog.xaml</c>.</summary>
public sealed partial class AiModelsDialog : XamlDialog
{
    public AiModelsDialog(IThemeService themeService, IServiceProvider services, AiModelsModel model)
        : base("AI manager", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public AiModelsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ModelList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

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
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            if (DownloadBox.IsFocused)
            {
                if (keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.Escape)
                {
                    if (keyEvent.ConsoleKey == ConsoleKey.Enter)
                    {
                        ViewModel.StartDownload();
                    }
                    ModelList.SetFocus();
                    return true;
                }
                return await base.HandleKeyEventAsync(keyEvent);
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter or ConsoleKey.A:
                    ViewModel.Activate();
                    return true;
                case ConsoleKey.D:
                    DownloadBox.SetFocus();
                    DownloadBox.SelectAll();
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
                case ConsoleKey.F5:
                    ViewModel.Read();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
