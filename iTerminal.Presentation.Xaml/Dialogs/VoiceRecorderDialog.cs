using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The voice recorder. Its layout is in <c>VoiceRecorderDialog.xaml</c>.</summary>
public sealed partial class VoiceRecorderDialog : XamlDialog
{
    public VoiceRecorderDialog(IThemeService themeService, IServiceProvider services, VoiceRecorderModel model)
        : base("Voice recorder", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public VoiceRecorderModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(72, Parent.ViewSize.Width), Math.Min(12, Parent.ViewSize.Height));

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
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    ViewModel.Enter();
                    return true;
                case ConsoleKey.T:
                    ViewModel.ToggleTranscription();
                    return true;
                case ConsoleKey.Escape when ViewModel.IsBusy:
                    ViewModel.Discard();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
