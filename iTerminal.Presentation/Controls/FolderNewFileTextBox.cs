using iConsole.Controls;
using iConsole.Services;
using iTerminal.Presentation.Model.Validations;

namespace iTerminal.Presentation.Controls;

public class FolderOrNewFileTextBox : TextBox
{
    public FolderOrNewFileTextBox(IBeepService beepService, IDateTimeProviderService dateTimeProviderService, IThemeService themeService) 
        : base(beepService, dateTimeProviderService, themeService)
    {
        ValidationModel = new FolderOrNewFilesValidationModel(TextModel, dateTimeProviderService);
    }
}
