using System.Globalization;
using iConsole.Localization;
using iTerminal.Application.Media.Audio;
using iTerminal.Application.Services;
using iTerminal.Application.Services.BackgroundStart;
using iTerminal.Application.Services.Documents;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Model;
using AppSettings = iTerminal.Domain.Data.Settings;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of an audio device box.</summary>
public sealed record DeviceChoice(string Id, string Name)
{
    public override string ToString() => Name;
}

/// <summary>A choice of a background service's start box.</summary>
public sealed record StartChoice(BackgroundStartMode Mode)
{
    public override string ToString() => Mode switch
    {
        BackgroundStartMode.Immediately => UiText.Get("SettingsPage.Immediately", "Immediately"),
        BackgroundStartMode.Delayed => string.Format(UiText.Get("SettingsPage.Delayed", "Delayed ({0:0} s)"), BackgroundStartService.DelayedStart.TotalSeconds),
        _ => UiText.Get("SettingsPage.OnDemand", "On demand"),
    };
}

/// <summary>A choice of a panel's sort order box.</summary>
public sealed record OrderChoice(PanelSortMode Mode)
{
    public override string ToString() => PanelSort.DisplayName(Mode);
}

public sealed partial class SettingsModel
{
    private IMusicPlayerService? _player;
    private IAudioDeviceService? _outputs;
    private Task<IReadOnlyList<AudioDevice>>? _inputProbe;
    private IReadOnlyList<DeviceChoice> _outputChoices = [];
    private IReadOnlyList<DeviceChoice> _inputChoices = [];
    private Action<PanelSide, PanelSort>? _applyOrder;

    /// <summary>The services the music, audio and order pages act on; any of them may be absent.</summary>
    public void UseDevices(IMusicPlayerService? player, IAudioDeviceService? outputs, IAudioInputDeviceService? inputs, Action<PanelSide, PanelSort> applyOrder)
    {
        _player = player;
        _outputs = outputs;
        _applyOrder = applyOrder;
        _outputChoices = Choices(outputs?.GetDevices());
        // Asking the recorder for its devices can start a process: never on the key handler.
        _inputProbe = inputs is null ? null : Task.Run(inputs.GetDevices);
    }

    /// <summary>The idle pass: the input devices, once they are known.</summary>
    public void Tick()
    {
        if (_inputProbe is { IsCompleted: true } probe)
        {
            _inputProbe = null;
            _inputChoices = Choices(probe.IsCompletedSuccessfully ? probe.Result : null);
            OnPropertyChanged(nameof(InputDevices));
            OnPropertyChanged(nameof(InputDevice));
        }
    }

    // ------------------------------------------------------------ Panel order

    public static IReadOnlyList<OrderChoice> Orders { get; } = [.. Enum.GetValues<PanelSortMode>().Select(mode => new OrderChoice(mode))];

    public OrderChoice LeftOrder
    {
        get => new(Sort(PanelSide.Left).Mode);
        set => SetSort(PanelSide.Left, value is null ? null : Sort(PanelSide.Left) with { Mode = value.Mode });
    }

    public OrderChoice RightOrder
    {
        get => new(Sort(PanelSide.Right).Mode);
        set => SetSort(PanelSide.Right, value is null ? null : Sort(PanelSide.Right) with { Mode = value.Mode });
    }

    public bool LeftReversed
    {
        get => Sort(PanelSide.Left).Descending;
        set => SetSort(PanelSide.Left, Sort(PanelSide.Left) with { Descending = value });
    }

    public bool RightReversed
    {
        get => Sort(PanelSide.Right).Descending;
        set => SetSort(PanelSide.Right, Sort(PanelSide.Right) with { Descending = value });
    }

    // ------------------------------------------------------------ Music and documents

    /// <summary>Without a player there is no volume to set.</summary>
    public bool HasPlayer => _player is not null;

    /// <summary>The playback volume, 0 to 100; the player keeps it.</summary>
    public int VolumeLevel
    {
        get => _player?.Volume ?? 0;
        set
        {
            if (_player is not null && _player.Volume != value)
            {
                _player.Volume = value;
            }
        }
    }

    public string MusicFolder
    {
        get => _settings.Get(AppSettings.MusicFolder) ?? string.Empty;
        set
        {
            Store(AppSettings.MusicFolder, (value ?? string.Empty).Trim());
            OnPropertyChanged();
            OnPropertyChanged(nameof(MusicHint));
        }
    }

    public string MusicHint => FolderHint(MusicFolder, MusicLibraryPaths.ResolveMusicFolder(_settings), "SettingsPage.MusicDefault", "Empty uses the system Music folder: {0}");

    public string DocumentsFolder
    {
        get => _settings.Get(AppSettings.DocumentsFolder) ?? string.Empty;
        set
        {
            Store(AppSettings.DocumentsFolder, (value ?? string.Empty).Trim());
            OnPropertyChanged();
            OnPropertyChanged(nameof(DocumentsHint));
        }
    }

    public string DocumentsHint => FolderHint(DocumentsFolder, DocumentLibraryPaths.ResolveDocumentsFolder(_settings), "SettingsPage.DocumentsDefault", "Empty uses the default folder: {0}");

    public bool Ocr
    {
        get => _settings.GetAsBool(AppSettings.DocumentsOcrEnabled) ?? false;
        set
        {
            SetBool(AppSettings.DocumentsOcrEnabled, value);
            OnPropertyChanged(nameof(OcrHint));
        }
    }

    public string OcrHint => Ocr
        ? UiText.Get("SettingsPage.Ocr", "Needs Tesseract on PATH. Applies to images indexed from now on.")
        : UiText.Get("SettingsPage.OcrOff", "Images are indexed by their embedded captions only.");

    // ------------------------------------------------------------ Audio

    public IReadOnlyList<DeviceChoice> OutputDevices => _outputChoices;

    public IReadOnlyList<DeviceChoice> InputDevices => _inputChoices;

    public DeviceChoice? OutputDevice
    {
        get => Chosen(_outputChoices, _player?.DeviceId ?? _settings.Get(AppSettings.MusicOutputDeviceId));
        set
        {
            if (value is not null && _outputs is not null)
            {
                Store(AppSettings.MusicOutputDeviceId, value.Id);
                if (_player is not null && (_player.DeviceId ?? string.Empty) != value.Id)
                {
                    _player.SetDevice(value.Id);
                }
            }
        }
    }

    public DeviceChoice? InputDevice
    {
        get => Chosen(_inputChoices, _settings.Get(AppSettings.MicrophoneInputDeviceId));
        set
        {
            if (value is not null)
            {
                Store(AppSettings.MicrophoneInputDeviceId, value.Id);
            }
        }
    }

    // ------------------------------------------------------------ Background start

    public static IReadOnlyList<StartChoice> StartModes { get; } =
        [new(BackgroundStartMode.Immediately), new(BackgroundStartMode.Delayed), new(BackgroundStartMode.OnDemand)];

    public StartChoice FolderIndexStart { get => Start(BackgroundServices.FolderIndex); set => SetStart(BackgroundServices.FolderIndex, value); }

    public StartChoice DocumentLibraryStart { get => Start(BackgroundServices.DocumentLibrary); set => SetStart(BackgroundServices.DocumentLibrary, value); }

    public StartChoice MusicLibraryStart { get => Start(BackgroundServices.MusicLibrary); set => SetStart(BackgroundServices.MusicLibrary, value); }

    public StartChoice OllamaStart { get => Start(BackgroundServices.OllamaServer); set => SetStart(BackgroundServices.OllamaServer, value); }

    public StartChoice UpdateCheckStart { get => Start(BackgroundServices.UpdateCheck); set => SetStart(BackgroundServices.UpdateCheck, value); }

    public StartChoice DependencyCheckStart { get => Start(BackgroundServices.RuntimeDependencyCheck); set => SetStart(BackgroundServices.RuntimeDependencyCheck, value); }

    public StartChoice NetworkStart { get => Start(BackgroundServices.NetworkInfo); set => SetStart(BackgroundServices.NetworkInfo, value); }

    public string FolderIndexLabel => BackgroundLabel(BackgroundServices.FolderIndex);
    public string DocumentLibraryLabel => BackgroundLabel(BackgroundServices.DocumentLibrary);
    public string MusicLibraryLabel => BackgroundLabel(BackgroundServices.MusicLibrary);
    public string OllamaServerLabel => BackgroundLabel(BackgroundServices.OllamaServer);
    public string UpdateCheckLabel => BackgroundLabel(BackgroundServices.UpdateCheck);
    public string RuntimeDependencyCheckLabel => BackgroundLabel(BackgroundServices.RuntimeDependencyCheck);
    public string NetworkInfoLabel => BackgroundLabel(BackgroundServices.NetworkInfo);

    public string BackgroundHint => string.Format(UiText.Get("Settings.BgHint", "Applies the next time iTerminal starts. Delayed starts after {0} s, or sooner when the feature is opened."), BackgroundStartService.DelayedStart.TotalSeconds.ToString("0", CultureInfo.InvariantCulture));

    private static string BackgroundLabel(string id) => BackgroundServices.All.First(service => service.Id == id).Label;

    private StartChoice Start(string id) => new(BackgroundStartService.ParseMode(_settings.Get(BackgroundStartService.SettingKey(id)), id));

    private void SetStart(string id, StartChoice? choice)
    {
        if (choice is not null && choice != Start(id))
        {
            Store(BackgroundStartService.SettingKey(id), choice.Mode.ToString());
        }
    }

    private PanelSort Sort(PanelSide side) => PanelSort.Parse(_settings.Get(PanelSort.SettingsKey(side.ToString())));

    private void SetSort(PanelSide side, PanelSort? sort)
    {
        if (sort is { } value && value != Sort(side))
        {
            Store(PanelSort.SettingsKey(side.ToString()), value.Serialize());
            _applyOrder?.Invoke(side, value);
        }
    }

    private static string FolderHint(string typed, string effective, string key, string english) =>
        typed.Length == 0 ? string.Format(UiText.Get(key, english), effective)
        : Directory.Exists(effective) ? UiText.Get("SettingsPage.FolderFound", "Folder found — it is indexed in the background.")
        : UiText.Get("SettingsPage.FolderMissing", "Folder does not exist yet.");

    private static IReadOnlyList<DeviceChoice> Choices(IReadOnlyList<AudioDevice>? devices) =>
        [.. (devices ?? []).Select(device => new DeviceChoice(device.Id, device.Name))];

    private static DeviceChoice? Chosen(IReadOnlyList<DeviceChoice> choices, string? id) =>
        choices.FirstOrDefault(choice => choice.Id == id) ?? choices.FirstOrDefault();
}
