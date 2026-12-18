using iConsole.Commands;
using iConsole.Data;
using iConsole.Services;
using iConsole.Controls.Viewers;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+G in the editor: asks for a line number and moves the cursor there. Its layout is in <c>GoToLineDialog.xaml</c>.</summary>
public sealed partial class GoToLineDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Go to the line the text names");
    }

    private readonly TextViewerControl _text;

    public GoToLineDialog(IThemeService themeService, IServiceProvider services, TextViewerControl text)
        : base("Go to line", themeService)
    {
        _text = text;
        ViewModel = new GoToLineModel();
        Go = new GoCommand(this);
        InitializeComponent(services, ViewModel);
    }

    public GoToLineModel ViewModel { get; }

    /// <summary>Enter: moves to the line, when the text names one.</summary>
    public ICommand Go { get; }

    /// <summary>Moves the text to the line and closes the dialog. Returns false, and keeps the dialog open, when the text is not a line.</summary>
    public bool Apply()
    {
        if (ViewModel.Target is not { } line)
        {
            return false;
        }
        _text.ShowLine(line, 0);
        Close();
        return true;
    }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Go);
    }
}
