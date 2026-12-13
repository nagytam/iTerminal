using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Unit Converter: a value, its category (length, mass, temperature, ...), the units to convert from and to, and the result, worked
/// out again as any of them changes. Tab moves between the value and the lists, F6 swaps the units. Its layout is in
/// <c>UnitConverterDialog.xaml</c>.
/// </summary>
public sealed partial class UnitConverterDialog : XamlDialog
{
    public UnitConverterDialog(IThemeService themeService, IServiceProvider services)
        : base("Unit Converter", themeService)
    {
        ViewModel = new UnitConverterModel();
        InitializeComponent(services, ViewModel);
    }

    public UnitConverterModel ViewModel { get; }

    /// <summary>The value box has the keyboard first: the number is what changes most.</summary>
    protected override iConsole.Controls.IControl? InitialFocus => ValueBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(90, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(ViewModel.Swap);
    }
}
