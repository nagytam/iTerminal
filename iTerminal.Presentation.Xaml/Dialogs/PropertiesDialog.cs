using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using Microsoft.Extensions.DependencyInjection;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+F12: the facts of a file or folder, and what can be changed of them. Ctrl+P edits who may do what, Ctrl+F removes the
/// download mark. Its layout is in <c>PropertiesDialog.xaml</c>.
/// </summary>
public sealed partial class PropertiesDialog : FormXamlDialog
{
    private const int InfoRows = 18;
    private const int MinInfoRows = 2;

    private readonly IServiceProvider _services;
    private readonly Action _applied;
    private readonly bool _canRemoveMark;
    private int _dateRows;

    public PropertiesDialog(IThemeService themeService, IServiceProvider services, string path, Action applied)
        : base("Properties", themeService)
    {
        _services = services;
        _applied = applied;
        var origins = services.GetService<iTerminal.Application.Services.Origin.IFileOriginService>();
        _canRemoveMark = origins is not null;
        ViewModel = new PropertiesModel(path, services.GetService<iTerminal.Application.Services.Properties.IFilePropertiesService>()
            ?? new iTerminal.Application.Services.Properties.FilePropertiesService(), origins,
            services.GetService<iTerminal.Application.Services.Labels.IFileLabelService>());
        InitializeComponent(services, ViewModel);
        Title = ViewModel.Title;
        KeepWhatTheSystemHas();
        if (services.GetService<iTerminal.Application.Services.AccessControl.IAccessControlService>() is not null)
        {
            Extras.Add(UiText.Get("Button.Permissions", "Permissions… (^P)"), ShowPermissionsAsync, 19);
        }
        if (_canRemoveMark)
        {
            Extras.Add(UiText.Get("Button.RemoveMark", "Remove mark (^F)"), () =>
            {
                ViewModel.AskRemoveMark();
                return Task.CompletedTask;
            }, 21);
        }
    }

    public PropertiesModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override int FormTop => 1;

    protected override IControl? InitialFocus => OperatingSystem.IsWindows() ? ReadOnlyBox : ModeBox;

    protected override Size? PreferredSize
    {
        get
        {
            if (Parent is null)
            {
                return null;
            }
            // The facts are as tall as the screen leaves room for.
            var facts = Math.Clamp((int)Parent.ViewSize.Height - 9 - _dateRows, MinInfoRows, InfoRows);
            return new Size(Math.Min(Math.Clamp((int)Parent.ViewSize.Width - 8, 50, 86), (int)Parent.ViewSize.Width),
                Math.Min(facts + 9 + _dateRows, (int)Parent.ViewSize.Height));
        }
    }

    public override bool Accept()
    {
        if (!ViewModel.Apply())
        {
            return false;
        }
        _applied();
        return true;
    }

    public override void Close()
    {
        ViewModel.Stop();
        base.Close();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Facts.Show(ViewModel);
    }

    public override void OnIdle()
    {
        if (ViewModel.TakeChange())
        {
            Facts.Show(ViewModel);
        }
        base.OnIdle();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (ViewModel.IsAsking)
        {
            yield return ("y", UiText.Get("DialogHint.RemoveMarkYes", "Remove the mark"));
            yield return ("n / Esc", UiText.Get("DialogHint.RemoveMarkNo", "Keep the mark"));
        }
        else if (_canRemoveMark)
        {
            yield return ("Ctrl+F", UiText.Get("DialogHint.RemoveMark", "Remove the download mark (asks y/n)"));
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            if (ViewModel.IsAsking)
            {
                // The question is answered ahead of the text boxes, so a y or n is never typed into a date.
                ViewModel.Answer(keyEvent.ConsoleKey == ConsoleKey.Y && !keyEvent.Alt && !keyEvent.Control);
                return true;
            }
            if (keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift && keyEvent.ConsoleKey == ConsoleKey.F)
            {
                ViewModel.AskRemoveMark();
                return true;
            }
            if (keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift && keyEvent.ConsoleKey == ConsoleKey.P)
            {
                await ShowPermissionsAsync();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private async Task ShowPermissionsAsync()
    {
        var dialog = new PermissionsDialog(ThemeService, _services,
            _services.GetRequiredService<iTerminal.Application.Services.AccessControl.IAccessControlService>());
        dialog.Load(ViewModel.Path);
        await ShowDialogAsync(dialog);
    }

    /// <summary>Windows has attributes and a creation date that can be set; elsewhere there are permission bits.</summary>
    private void KeepWhatTheSystemHas()
    {
        var panel = (StackPanel)Root!;
        if (OperatingSystem.IsWindows())
        {
            panel.Remove(ModeBox);
            _dateRows = 3;
        }
        else
        {
            foreach (var control in new IControl[] { ReadOnlyBox, HiddenBox, SystemBox, ArchiveBox, CreatedBox })
            {
                panel.Remove(control);
            }
            _dateRows = 2;
        }
    }
}
