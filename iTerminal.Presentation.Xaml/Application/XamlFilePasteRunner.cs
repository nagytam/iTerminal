using iConsole.Controls;
using iConsole.Data;
using iTerminal.Presentation.Services.Clipboard;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// Copies or moves the files of a paste with the XAML screen's transfer: its progress window, and the same conflict prompts as copy. The
/// sources and targets are already planned by the paste, so the transfer only does them.
/// </summary>
public sealed class XamlFilePasteRunner(IServiceProvider services) : IFilePasteRunner
{
    public Task StartAsync(bool cut, Control host, IReadOnlyList<Url> sources, IReadOnlyList<Url> targets, Url targetFolder)
    {
        // The XAML screen shows its own progress window, so the host control is not needed. With no main screen up, nothing runs.
        if (MainScreenLocator.Find(services) is { } screen)
        {
            var pairs = sources.Zip(targets, (source, target) => new ShellViewModel.PastePair(LocalPath(source), LocalPath(target))).ToList();
            screen.StartPaste(cut, pairs, []);
        }
        return Task.CompletedTask;
    }

    /// <summary>The path a local URL names; a plain path is its own URL.</summary>
    private static string LocalPath(Url url) =>
        url.FullUrl.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ? url.Path : url.FullUrl;
}
