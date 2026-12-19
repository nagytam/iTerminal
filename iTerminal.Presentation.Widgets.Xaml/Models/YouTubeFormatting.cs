using iTerminal.Application.Services.FileAssociations;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data.Music;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Viewers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Services.YouTube;
using iConsole.Localization;
namespace iTerminal.Presentation.Widgets.Xaml.Models;

public static class YouTubeFormatting
{
    public const int SearchCount = 25;

    public static string FormatDuration(TimeSpan duration) =>
        duration.TotalHours >= 1
            ? $"{(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}"
            : $"{duration.Minutes}:{duration.Seconds:00}";
}
