using iConsole.Dialogs;

namespace iTerminal.Presentation.Xaml.Services;

/// <summary>
/// A tool the main screen's Tools dialog offers, such as a widget. The XAML widgets project registers its tools, so the main screen
/// opens them without referencing that project, the way the original's <c>IToolsMenuContribution</c> keeps Presentation apart from the widgets.
/// </summary>
public interface IXamlTool
{
    /// <summary>The name in the list.</summary>
    string Title { get; }

    /// <summary>What it does: the line under the list while the tool is under the cursor.</summary>
    string Description { get; }

    /// <summary>The name the menu finds the tool by, the same in every language.</summary>
    string Id { get; }

    /// <summary>The key that opens the tool from the panels, or null for one reached only through the menu.</summary>
    iConsole.Data.Key? Key => null;

    /// <summary>A new dialog of the tool, opened over the main screen.</summary>
    Dialog Create(IServiceProvider services);
}
