using iConsole.Controls;
using iConsole.Controls.Tabs;
using iConsole.Data;
using iConsole.Localization;
using iTerminal.Application.Media.Audio;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// The audio devices: the output the music plays through, and the microphone that voice input records from. Each list starts
/// with the system default. A choice is stored at once, and the music player switches output at once too.
///
/// <para>The microphone list is read on a background task (a Linux list is a child program), and the output list is read
/// from the audio service's cache, which a background probe fills in. Both are put into the page from <see cref="OnIdle"/>
/// on the UI thread, so a list that lands late still shows.</para>
/// </summary>
public class SettingsAudioTabPage : TabPage
{
    private readonly ISettingsService _settingsService;
    private readonly IAudioDeviceService? _outputService;
    private readonly IAudioInputDeviceService? _inputService;
    private readonly IMusicPlayerService? _musicPlayerService;
    private readonly ComboBox<AudioDevice> _outputCombo;
    private readonly ComboBox<AudioDevice> _inputCombo;
    private readonly Label _outputLabel;
    private readonly Label _inputLabel;
    private readonly Label _hintLabel;
    private IReadOnlyList<AudioDevice> _shownOutputs = [];
    private Task<IReadOnlyList<AudioDevice>>? _inputProbe;
    private bool _populating;

    public SettingsAudioTabPage(
        ISettingsService settingsService,
        IThemeService themeService,
        IAudioDeviceService? outputService = null,
        IAudioInputDeviceService? inputService = null,
        IMusicPlayerService? musicPlayerService = null)
        : base(UiText.Get("SettingsTab.Audio", "9-Audio "), themeService)
    {
        HotConsoleKey = ConsoleKey.D9;
        _settingsService = settingsService ?? NullSettingsService.Instance;
        _outputService = outputService;
        _inputService = inputService;
        _musicPlayerService = musicPlayerService;

        _outputLabel = new Label(UiText.Get("Settings.AudioOutput", "Output device (music):"), themeService);
        _outputCombo = new ComboBox<AudioDevice>(themeService) { DisplaySelector = device => device.Name };
        _outputCombo.ValueChanged += OnOutputChanged;

        _inputLabel = new Label(UiText.Get("Settings.AudioInput", "Input device (microphone):"), themeService);
        _inputCombo = new ComboBox<AudioDevice>(themeService) { DisplaySelector = device => device.Name };
        _inputCombo.ValueChanged += OnInputChanged;

        _hintLabel = new Label(UiText.Get("Settings.AudioHint", "Music plays on the output; voice input records from the input."), themeService);

        AddControl(_outputLabel);
        AddControl(_outputCombo);
        AddControl(_inputLabel);
        AddControl(_inputCombo);
        AddControl(_hintLabel);
    }

    public override Task OnInitializeAsync()
    {
        PopulateOutputs();
        if (_inputService is { } inputService)
        {
            // The probe returns its own list; the page reads it from OnIdle, never from this task's continuation.
            _inputProbe = Task.Run(() => inputService.GetDevices());
        }

        return base.OnInitializeAsync();
    }

    public override void OnIdle()
    {
        base.OnIdle();

        if (_inputProbe is { IsCompleted: true } probe)
        {
            _inputProbe = null;
            PopulateInputs(probe.IsCompletedSuccessfully ? probe.Result : []);
        }

        // The output list changes when a background probe lands; the cache hands back the same content until then.
        if (_outputService is not null && !_outputService.GetDevices().SequenceEqual(_shownOutputs))
        {
            PopulateOutputs();
        }
    }

    private void PopulateOutputs()
    {
        _shownOutputs = _outputService?.GetDevices() ?? [];
        // The player is the source of truth once it exists; the stored choice stands in when there is no player.
        string current = _musicPlayerService is not null
            ? _musicPlayerService.DeviceId ?? string.Empty
            : _settingsService.Get(Settings.MusicOutputDeviceId) ?? string.Empty;
        Fill(_outputCombo, _shownOutputs, current);
    }

    private void PopulateInputs(IReadOnlyList<AudioDevice> devices)
    {
        Fill(_inputCombo, devices, _settingsService.Get(Settings.MicrophoneInputDeviceId) ?? string.Empty);
    }

    /// <summary>Shows <paramref name="devices"/> with the one whose id is <paramref name="currentId"/> selected, or the default when it is gone.</summary>
    private void Fill(ComboBox<AudioDevice> combo, IReadOnlyList<AudioDevice> devices, string currentId)
    {
        _populating = true;
        try
        {
            List<AudioDevice> items = devices.ToList();
            combo.SetItems(items);
            int index = items.FindIndex(device => string.Equals(device.Id, currentId, StringComparison.Ordinal));
            if (index < 0)
            {
                index = items.FindIndex(device => device.IsDefault);
            }

            combo.SelectedIndex = index < 0 ? 0 : index;
        }
        finally
        {
            _populating = false;
        }
    }

    private void OnOutputChanged(object? sender, EventArgs e)
    {
        if (_populating || _outputCombo.SelectedItem is not { } device)
        {
            return;
        }

        if (!string.Equals(_settingsService.Get(Settings.MusicOutputDeviceId) ?? string.Empty, device.Id, StringComparison.Ordinal))
        {
            _settingsService.Set(Settings.MusicOutputDeviceId, device.Id);
        }

        if (_musicPlayerService is not null && (_musicPlayerService.DeviceId ?? string.Empty) != device.Id)
        {
            _musicPlayerService.SetDevice(device.Id);
        }
    }

    private void OnInputChanged(object? sender, EventArgs e)
    {
        if (_populating || _inputCombo.SelectedItem is not { } device)
        {
            return;
        }

        // Read by the microphone factory when the next recording starts.
        if (!string.Equals(_settingsService.Get(Settings.MicrophoneInputDeviceId) ?? string.Empty, device.Id, StringComparison.Ordinal))
        {
            _settingsService.Set(Settings.MicrophoneInputDeviceId, device.Id);
        }
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        _outputLabel.Position = new Position(0, 0);
        _outputLabel.ViewSize = new Size(ViewSize.Width, 1);
        _outputCombo.Position = new Position(0, 1);
        _outputCombo.ViewSize = new Size(ViewSize.Width, 1);

        _inputLabel.Position = new Position(0, 3);
        _inputLabel.ViewSize = new Size(ViewSize.Width, 1);
        _inputCombo.Position = new Position(0, 4);
        _inputCombo.ViewSize = new Size(ViewSize.Width, 1);

        _hintLabel.Position = new Position(0, 6);
        _hintLabel.ViewSize = new Size(ViewSize.Width, 1);
    }
}
