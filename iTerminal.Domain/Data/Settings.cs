namespace iTerminal.Domain.Data;

public static class Settings
{
    /// <summary>
    /// The former switch of both quote indicators. Still read as the fallback of the Bitcoin and Ethereum switches, so a
    /// choice made before each had its own switch keeps applying; the Indicators page no longer writes it.
    /// </summary>
    public const string IsQuotesIndicatorEnabled = nameof(IsQuotesIndicatorEnabled);
    public const string IsBitcoinIndicatorEnabled = nameof(IsBitcoinIndicatorEnabled);
    public const string IsEthereumIndicatorEnabled = nameof(IsEthereumIndicatorEnabled);
    public const string IsDateIndicatorEnabled = nameof(IsDateIndicatorEnabled);
    public const string IsTimeIndicatorEnabled = nameof(IsTimeIndicatorEnabled);
    public const string IsBatteryIndicatorEnabled = nameof(IsBatteryIndicatorEnabled);
    public const string IsTaskIndicatorEnabled = nameof(IsTaskIndicatorEnabled);
    public const string IsAudioIndicatorEnabled = nameof(IsAudioIndicatorEnabled);

    /// <summary>Prefix of the start mode of each configurable background service: <c>BackgroundStart.&lt;service&gt;</c>, one of <c>Immediately</c>, <c>Delayed</c>, <c>OnDemand</c>.</summary>
    public const string BackgroundStartPrefix = "BackgroundStart.";
    public const string IsWeatherIndicatorEnabled = nameof(IsWeatherIndicatorEnabled);

    /// <summary>
    /// The keyboard input language shown in the menu bar. On by default; a click switches the focused window to the next installed layout.
    /// </summary>
    public const string IsKeyboardLayoutIndicatorEnabled = nameof(IsKeyboardLayoutIndicatorEnabled);
    public const string IsOnlineIndicatorEnabled = nameof(IsOnlineIndicatorEnabled);
    public const string NetworkConnectionProfiles = nameof(NetworkConnectionProfiles);

    /// <summary>The saved SSH and PowerShell remoting connections of the remote connection manager, as JSON.</summary>
    public const string RemoteConnections = nameof(RemoteConnections);

    /// <summary>The searches saved from Find Files, as JSON.</summary>
    public const string SavedSearches = nameof(SavedSearches);

    /// <summary>The saved workspaces (named screen layouts) of the workspace manager, as JSON, in the order they were saved.</summary>
    public const string Workspaces = nameof(Workspaces);

    /// <summary>The name of the workspace last saved or switched to.</summary>
    public const string ActiveWorkspace = nameof(ActiveWorkspace);

    /// <summary>The language of the interface chosen in the language dialog (<c>en</c>, <c>de</c>, ...), restored at start-up.</summary>
    public const string Language = nameof(Language);

    /// <summary>The colour theme chosen in the theme manager, restored at start-up.</summary>
    public const string Theme = nameof(Theme);

    /// <summary>Root folder the music library indexer walks. Empty means the OS "Music" folder.</summary>
    public const string MusicFolder = nameof(MusicFolder);

    public const string MusicVolume = nameof(MusicVolume);
    public const string MusicOutputDeviceId = nameof(MusicOutputDeviceId);
    /// <summary>The microphone voice input records from. Empty means the system default input.</summary>
    public const string MicrophoneInputDeviceId = nameof(MicrophoneInputDeviceId);
    public const string MusicRepeatMode = nameof(MusicRepeatMode);
    public const string MusicShuffle = nameof(MusicShuffle);
    public const string MusicMuted = nameof(MusicMuted);

    /// <summary>
    /// Position in the queue of the track that was cued when the app closed. A setting rather than a
    /// column on the queue table because it is a cursor into that list, not a property of any row,
    /// and it moves — every time a track ends — without the queue itself changing at all.
    /// </summary>
    public const string MusicCurrentIndex = nameof(MusicCurrentIndex);

    /// <summary>
    /// Root folder the document indexer walks. Empty means the built-in default, which
    /// <see cref="Services.Documents.DocumentLibraryService.ResolveDocumentsFolder"/> resolves.
    /// </summary>
    public const string DocumentsFolder = nameof(DocumentsFolder);

    /// <summary>
    /// Whether images are put through OCR while indexing. Off by default: OCR is seconds per image
    /// and only pays for itself on a folder of scans, so it is the user's call rather than
    /// something a first run springs on them.
    /// </summary>
    public const string DocumentsOcrEnabled = nameof(DocumentsOcrEnabled);

    /// <summary>
    /// The "Verify after copy" check box of the Copy and Move dialogs: hash the source and the copy after each file and compare.
    /// Off by default (it reads every file twice more); remembered from the last transfer started, read when the dialog opens.
    /// </summary>
    public const string TransferVerifyAfterCopy = nameof(TransferVerifyAfterCopy);

    /// <summary>
    /// The "Resume a partial copy" check box of the Copy dialog: a file copy that was stopped part way is continued from where it stopped,
    /// when the copy already there is the start of the source. Off by default; remembered from the last transfer started.
    /// </summary>
    public const string TransferResume = nameof(TransferResume);

    /// <summary>
    /// The "Bandwidth limit" box of the Copy dialog, in KiB a second; 0 or less means no limit. Remembered from the last transfer started.
    /// </summary>
    public const string TransferBandwidthKiB = nameof(TransferBandwidthKiB);

    /// <summary>
    /// The feature flag for Sixel bitmaps (the image viewer and the splash emblem). On by default, and then used only where the
    /// terminal is detected to draw Sixel; off draws the ASCII art and the text splash everywhere. Read live, so it applies the
    /// next time a picture is drawn.
    /// </summary>
    public const string SixelEnabled = nameof(SixelEnabled);

    /// <summary>
    /// The screen saver chosen in the Settings tab: <c>Starfield</c> (the default), <c>Off</c>, <c>MatrixRain</c> or <c>Clock</c>.
    /// Read by the overlay each time it checks for idleness, so a change applies without a restart.
    /// </summary>
    public const string ScreenSaverEffect = nameof(ScreenSaverEffect);

    /// <summary>Minutes without a key press or a click before the screen saver starts. Five by default, between 1 and 240.</summary>
    public const string ScreenSaverIdleMinutes = nameof(ScreenSaverIdleMinutes);

    /// <summary>
    /// The viewer and editor plug-ins the user loaded in the plug-in manager, as a JSON array of file names. They load again at start-up.
    /// A plug-in that fails to load stays in the list until the user unloads it.
    /// </summary>
    public const string LoadedPlugins = nameof(LoadedPlugins);
}
