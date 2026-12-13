using iConsole.Data;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F11: the order of the active panel, by name, extension, size or date, or as the drive lists it, and whether reversed. Up/Down
/// and Enter choose; the first letter of a key chooses it at once; R reverses and leaves the dialog open, since the direction is usually
/// wanted with a key. Its layout is in <c>SortDialog.xaml</c>.
/// </summary>
public sealed partial class SortDialog : FormXamlDialog
{
    private readonly Action<PanelOrder> _apply;

    public SortDialog(IThemeService themeService, IServiceProvider services, SortModel model, Action<PanelOrder> apply)
        : base("Sort by", themeService)
    {
        ViewModel = model;
        _apply = apply;
        InitializeComponent(services, ViewModel);
    }

    public SortModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(56, Parent.ViewSize.Width), Math.Min(11, Parent.ViewSize.Height));

    public override bool Accept()
    {
        _apply(ViewModel.Chosen);
        return true;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (char.ToLowerInvariant(keyEvent.KeyChar) == 'r')
            {
                ViewModel.Reverse();
                return true;
            }
            if (ViewModel.ChoiceFor(keyEvent.KeyChar) is { } choice)
            {
                ViewModel.Current = choice;
                _apply(ViewModel.Chosen);
                Close();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
