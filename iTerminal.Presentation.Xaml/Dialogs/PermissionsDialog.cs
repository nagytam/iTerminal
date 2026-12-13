using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Security > Permissions: the access control list of a file or folder. Its layout is in <c>PermissionsDialog.xaml</c>.</summary>
public sealed partial class PermissionsDialog : XamlDialog
{
    private readonly IServiceProvider _services;

    public PermissionsDialog(IThemeService themeService, IServiceProvider services, PermissionsModel model)
        : base("Permissions", themeService)
    {
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Read();
    }

    public PermissionsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => EntryList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 9 / 10, Math.Min(18, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (plain)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar:
                    ViewModel.CycleRights();
                    return true;
                case ConsoleKey.Insert:
                case ConsoleKey.A:
                    if (ViewModel.Info is { } info)
                    {
                        var form = new AclEntryModel(info.Presets);
                        await ShowDialogAsync(new AclEntryDialog(ThemeService, _services, form, () => ViewModel.Add(form.Principal.Trim(), form.Kind.Kind, form.Rights)));
                    }
                    return true;
                case ConsoleKey.Delete:
                case ConsoleKey.D:
                    ViewModel.AskRemove();
                    return true;
                case ConsoleKey.I:
                    ViewModel.ToggleInheritance();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Read();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>The form that adds an entry. Its layout is in <c>AclEntryDialog.xaml</c>.</summary>
public sealed partial class AclEntryDialog : FormXamlDialog
{
    private readonly Action _add;

    public AclEntryDialog(IThemeService themeService, IServiceProvider services, AclEntryModel model, Action add)
        : base("Add an entry", themeService)
    {
        ViewModel = model;
        _add = add;
        InitializeComponent(services, ViewModel);
    }

    public AclEntryModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PrincipalBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(9, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (!ViewModel.Validate())
        {
            return false;
        }
        _add();
        return true;
    }
}
