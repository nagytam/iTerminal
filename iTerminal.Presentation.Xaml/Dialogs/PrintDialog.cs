using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+P: print and the printer's queue. Its layout is in <c>PrintDialog.xaml</c>.</summary>
public sealed partial class PrintDialog : XamlDialog
{
    public PrintDialog(IThemeService themeService, IServiceProvider services, PrintModel model)
        : base("Print", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public PrintModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => JobList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(84, Parent.ViewSize.Width), Math.Min(21, Parent.ViewSize.Height));

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Print");
        yield return ("←→", "Printer");
        yield return ("+/-", "Copies");
        yield return ("P", "Hold or resume");
        yield return ("Del", "Cancel");
        yield return ("Esc", "Close");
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

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            // The question is answered by y; any other key, Esc included, only withdraws it.
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    ViewModel.Print();
                    return true;
                case ConsoleKey.LeftArrow:
                    ViewModel.ChoosePrinter(-1);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.ChoosePrinter(1);
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskCancel();
                    return true;
                case ConsoleKey.F5:
                    ViewModel.ReadQueue();
                    return true;
            }
            switch (keyEvent.KeyChar)
            {
                case '+':
                    ViewModel.ChangeCopies(1);
                    return true;
                case '-':
                    ViewModel.ChangeCopies(-1);
                    return true;
                case 'p' or 'P':
                    ViewModel.HoldOrResume();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
