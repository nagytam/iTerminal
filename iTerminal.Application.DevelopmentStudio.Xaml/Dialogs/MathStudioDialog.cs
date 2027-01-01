using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Presentation.Xaml.Dialogs;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Dialogs;

/// <summary>
/// The Math studio: an interactive session in Wolfram Language or Octave syntax. Enter evaluates the input line, and Up and Down
/// recall the earlier inputs. Its layout is in <c>MathStudioDialog.xaml</c>.
/// </summary>
public sealed partial class MathStudioDialog : XamlDialog
{
    public MathStudioDialog(IThemeService themeService, IServiceProvider services, MathStudioModel model)
        : base("Math studio", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public MathStudioModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => InputBox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    ViewModel.Execute(ViewModel.Input);
                    return true;
                case ConsoleKey.UpArrow:
                    ViewModel.PreviousInput();
                    return true;
                case ConsoleKey.DownArrow:
                    ViewModel.NextInput();
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}
