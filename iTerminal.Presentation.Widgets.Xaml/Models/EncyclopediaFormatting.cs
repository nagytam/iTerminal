using iTerminal.Application.Services.FileAssociations;
using iTerminal.Application.Services;
using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Viewers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Services.Encyclopedia;
using iConsole.Localization;
namespace iTerminal.Presentation.Widgets.Xaml.Models;

public static class EncyclopediaFormatting
{
    public static string KeyHints => iConsole.Localization.UiText.Get("Hints.Encyclopedia", "Enter:search/read  Tab:field  F3:whole  F2:browser  Esc:close");

    public const string SourceKey = "Encyclopedia.Source";

    public const string QueryKey = "Encyclopedia.Query";
}
