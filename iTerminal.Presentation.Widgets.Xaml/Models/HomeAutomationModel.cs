using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Services.HomeAutomation;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>A question the dialog is waiting to have answered; the next key answers it.</summary>
public enum HomePrompt
{
    None,
    Switch,
}

/// <summary>
/// Tools > Home Automation: the entities of a Home Assistant instance, grouped by domain, with their states. Enter switches the
/// entity under the cursor after a Y answer; R reads the states again. The states are read on a background task and land on the
/// idle passes, and a switch is sent the same way.
/// </summary>
public sealed class HomeAutomationModel(ISettingsService settings, IPasswordManager passwords) : ObservableModel
{
    private IReadOnlyList<HomeEntity> _entities = [];
    private HomeAssistantClient? _client;
    private Task<IReadOnlyList<HomeEntity>>? _load;
    private Task? _switch;
    private HomeEntity? _pending;
    private HomePrompt _prompt;
    private string _status = string.Empty;

    /// <summary>The entities, sorted by domain and then by name.</summary>
    public IReadOnlyList<HomeEntity> Entities
    {
        get => _entities;
        private set => Set(ref _entities, value);
    }

    /// <summary>What the last action did, or what is missing before it can run.</summary>
    public string Status
    {
        get => _status;
        private set
        {
            if (Set(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusAndHints));
            }
        }
    }

    /// <summary>The question waiting for an answer, or <see cref="HomePrompt.None"/>.</summary>
    public HomePrompt Prompt
    {
        get => _prompt;
        private set
        {
            if (Set(ref _prompt, value))
            {
                OnPropertyChanged(nameof(StatusAndHints));
            }
        }
    }

    /// <summary>The status and the key hints, on the one line the dialog has at its foot.</summary>
    public string StatusAndHints
    {
        get
        {
            var hints = Prompt == HomePrompt.Switch
                ? "Y:yes  any other key:no"
                : "Enter:switch (asks first)  R:refresh  Esc:close";
            return string.IsNullOrEmpty(Status) ? hints : $"{Status}   {hints}";
        }
    }

    /// <summary>Reads the states: the first read, and each R.</summary>
    public void Refresh()
    {
        if (_load is not null)
        {
            return;
        }
        _client = HomeAssistantConnection.Connect(settings, passwords, out var problem);
        if (_client is null)
        {
            Status = problem ?? string.Empty;
            return;
        }
        Status = "Reading the entities…";
        _load = _client.StatesAsync();
    }

    /// <summary>On the idle passes: the states and the switches, as they land.</summary>
    public void Tick()
    {
        if (_load is { IsCompleted: true } load)
        {
            _load = null;
            if (load.IsFaulted)
            {
                Status = $"Could not reach Home Assistant: {load.Exception?.GetBaseException().Message}";
            }
            else
            {
                Entities = [.. load.Result.OrderBy(entity => entity.Domain, StringComparer.Ordinal).ThenBy(entity => entity.Name, StringComparer.CurrentCultureIgnoreCase)];
                var on = Entities.Count(entity => entity.IsOn);
                Status = $"{Entities.Count} entities, {on} on.";
            }
        }

        if (_switch is { IsCompleted: true } switched)
        {
            _switch = null;
            if (switched.IsFaulted)
            {
                Status = $"Could not switch: {switched.Exception?.GetBaseException().Message}";
            }
            else
            {
                Status = "Switched. Reading the entities again…";
                Refresh();
            }
        }
    }

    /// <summary>Enter: asks before the entity under the cursor is switched.</summary>
    public void RequestSwitch(HomeEntity? entity)
    {
        if (entity is null)
        {
            Status = "No entity under the cursor.";
            return;
        }
        if (!entity.CanSwitch)
        {
            Status = "Only lights, switches, input booleans and fans are switched here.";
            return;
        }
        if (_client is null || _load is not null || _switch is not null)
        {
            Status = "Wait for the current action, or press R.";
            return;
        }
        _pending = entity;
        Prompt = HomePrompt.Switch;
        Status = $"Turn {entity.Name} {(entity.IsOn ? "off" : "on")}? Y/N";
    }

    /// <summary>Answers the question the dialog is waiting on. Any key other than Y answers no.</summary>
    public void Answer(bool yes)
    {
        var entity = _pending;
        _pending = null;
        Prompt = HomePrompt.None;
        if (!yes || entity is null || _client is null)
        {
            Status = "Cancelled.";
            return;
        }
        Status = $"Switching {entity.Name}…";
        _switch = _client.ToggleAsync(entity);
    }
}
