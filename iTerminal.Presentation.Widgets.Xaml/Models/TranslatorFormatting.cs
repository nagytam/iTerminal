using iTerminal.Application.Services;
using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Editors;
using iConsole.Controls.Viewers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Services.Translation;
using System.Text;
using iConsole.Localization;
namespace iTerminal.Presentation.Widgets.Xaml.Models;

public static class TranslatorFormatting
{
    public static string KeyHints => iConsole.Localization.UiText.Get("Hints.Translator", "F5:translate  F6:swap  F7:detect  F8:clear  Tab:next field  Esc:close");

    public const string SourceKey = "Translator.Source";

    public const string TargetKey = "Translator.Target";

    public const string EngineKey = "Translator.Engine";

    /// <summary>Breaks each line at a space where it can, and at the width where there is none (Chinese and Japanese have no spaces).</summary>
    public static List<string> Wrap(string text, int width)
    {
        List<string> lines = [];
        if (text.Length == 0)
        {
            return lines;
        }

        foreach (string paragraph in text.Replace("\r\n", "\n").Split('\n'))
        {
            string rest = paragraph;
            while (rest.Length > width)
            {
                int cut = rest.LastIndexOf(' ', width);
                if (cut <= 0)
                {
                    cut = width;
                }

                lines.Add(rest[..cut].TrimEnd());
                rest = rest[cut..].TrimStart();
            }

            lines.Add(rest);
        }

        return lines;
    }
}
