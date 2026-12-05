using iConsole.Controls;
using iConsole.Services;
using iTerminal.Presentation.Model.Validations;

namespace iTerminal.Presentation.Controls;

public class PathTextBox : TextBox
{
    public PathTextBox(IBeepService beepService, IDateTimeProviderService dateTimeProviderService, IThemeService themeService) 
        : base(beepService, dateTimeProviderService, themeService)
    {
        ValidationModel = new PathValidationModel(TextModel, dateTimeProviderService);
    }
}
