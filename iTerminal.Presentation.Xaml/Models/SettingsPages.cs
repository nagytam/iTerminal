using System.Globalization;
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

/// <summary>A choice of the volume box.</summary>
public sealed record VolumeChoice(int Percent)
{
    public override string ToString() => $"{Percent}%";
}

/// <summary>A choice of a background service's start box.</summary>
public sealed record StartChoice(BackgroundStartMode Mode)
{
    public override string ToString() => Mode switch
    {
        BackgroundStartMode.Immediately => "Immediately",
        BackgroundStartMode.Delayed => $"Delayed ({BackgroundStartService.DelayedStart.TotalSeconds.ToString("0", CultureInfo.InvariantCulture)} s)",
        _ => "On demand",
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

    public static IReadOnlyList<VolumeChoice> Volumes { get; } = [.. Enumerable.Range(0, 21).Select(step => new VolumeChoice(step * 5))];

    public VolumeChoice Volume
    {
        get => new((int)Math.Round((_player?.Volume ?? 100) / 5.0) * 5);
        set
        {
            if (value is not null && _player is not null && _player.Volume != value.Percent)
            {
                _player.Volume = value.Percent;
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

    public string MusicHint => FolderHint(MusicFolder, MusicLibraryPaths.ResolveMusicFolder(_settings), "the system Music folder");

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

    public string DocumentsHint => FolderHint(DocumentsFolder, DocumentLibraryPaths.ResolveDocumentsFolder(_settings), "the default folder");

    public bool Ocr
    {
        get => _settings.GetAsBool(AppSettings.DocumentsOcrEnabled) ?? false;
        set => SetBool(AppSettings.DocumentsOcrEnabled, value);
    }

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

    private static string FolderHint(string typed, string effective, string fallback) =>
        typed.Length == 0 ? $"Empty uses {fallback}: {effective}"
        : Directory.Exists(effective) ? "Folder found; it is indexed in the background."
        : "Folder does not exist yet.";

    private static IReadOnlyList<DeviceChoice> Choices(IReadOnlyList<AudioDevice>? devices) =>
        [.. (devices ?? []).Select(device => new DeviceChoice(device.Id, device.Name))];

    private static DeviceChoice? Chosen(IReadOnlyList<DeviceChoice> choices, string? id) =>
        choices.FirstOrDefault(choice => choice.Id == id) ?? choices.FirstOrDefault();
}
