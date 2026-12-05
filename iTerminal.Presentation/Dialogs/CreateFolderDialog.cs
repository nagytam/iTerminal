using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Model.Validations;

namespace iTerminal.Presentation.Dialogs;

/// <summary>Create-folder dialog. All behavior lives in <see cref="CreateEntryDialog"/>.</summary>
public class CreateFolderDialog : CreateEntryDialog
{
    public string NewFolderName => NewEntryName;

    public CreateFolderDialog(
        IContentModelService contentModelService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService
        )
        : this(new FolderTextBox(beepService, dateTimeProviderService, themeService), contentModelService, themeService)
    {
    }

    private CreateFolderDialog(FolderTextBox textBoxName, IContentModelService contentModelService, IThemeService themeService)
        : base(
            nameof(CreateFolderDialog),
            iConsole.Localization.UiText.Get("Dialog.CreateFolder", "Create folder"),
            textBoxName,
            new CreateFolderCommand((FolderValidationModel)textBoxName.ValidationModel!, contentModelService),
            themeService)
    {
    }
}
