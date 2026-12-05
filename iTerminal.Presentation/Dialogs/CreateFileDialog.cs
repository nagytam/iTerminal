using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Model.Validations;

namespace iTerminal.Presentation.Dialogs;

/// <summary>Create-file dialog. All behavior lives in <see cref="CreateEntryDialog"/>.</summary>
public class CreateFileDialog : CreateEntryDialog
{
    public string NewFileName => NewEntryName;

    public CreateFileDialog(
        IContentModelService contentModelService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService
        )
        : this(new NewFileTextBox(beepService, dateTimeProviderService, themeService), contentModelService, themeService)
    {
    }

    private CreateFileDialog(NewFileTextBox textBoxName, IContentModelService contentModelService, IThemeService themeService)
        : base(
            nameof(CreateFileDialog),
            iConsole.Localization.UiText.Get("Dialog.CreateFile", "Create file"),
            textBoxName,
            new CreateFileCommand((NewFileValidationModel)textBoxName.ValidationModel!, contentModelService),
            themeService)
    {
    }
}
