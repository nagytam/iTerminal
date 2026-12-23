using iConsole.Jobs;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// On macOS, shows once a notice that the Alt chords need the terminal's Option key to act as Meta: Terminal.app sends Option as a
/// special character unless told otherwise, so Alt+F1 and Alt+letter do nothing until it is set. The notice is shown a few seconds
/// after start, for <see cref="Duration"/>, and is not shown again once it has been.
/// </summary>
public class OptionMetaHintJob(ISettingsService settings, INotificationService notifications) : Job
{
    /// <summary>The setting that records the notice has been shown. Not a <c>__</c> key: the settings service keeps those out of its cache.</summary>
    public const string ShownSettingKey = "Hint.OptionAsMeta";

    internal static readonly TimeSpan Duration = TimeSpan.FromSeconds(20);

    /// <summary>How long after start the notice goes up, so it does not compete with the first screen.</summary>
    public TimeSpan ShowDelay { get; init; } = TimeSpan.FromSeconds(4);

    /// <summary>Whether the notice is due: macOS only, and not yet shown.</summary>
    internal static bool IsDue(bool isMacOs, string? shownValue) => isMacOs && shownValue != "1";

    protected override async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(ShowDelay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!IsDue(OperatingSystem.IsMacOS(), settings.Get(ShownSettingKey)))
        {
            return;
        }

        notifications.Notify(
            UiText.Get("Hint.OptionMeta.Title", "Alt keys need Option as Meta"),
            UiText.Get("Hint.OptionMeta.Message", "Terminal: Settings > Profiles > Keyboard > Use Option as Meta key. iTerm2: Profiles > Keys."),
            NotificationSeverity.Info,
            Duration);
        settings.Set(ShownSettingKey, "1");
        settings.Write();
    }
}
