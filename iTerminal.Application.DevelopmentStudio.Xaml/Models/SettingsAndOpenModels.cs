using iTerminal.Application.DevelopmentStudio.Dialogs;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.Services;
using iTerminal.Domain.Model.Dotnet;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>The studio's settings, the same keys as the original studio's. Each change is kept at once.</summary>
public sealed class StudioSettingsModel : ObservableModel
{
    public const string Footer = "F5 restore layout  F6 forget analysis times  Esc close";

    private readonly ISettingsService _settings;
    private Task<IReadOnlyList<DotnetSdk>>? _search;
    private IReadOnlyList<DotnetSdk> _found = [];
    private IReadOnlyList<string> _sdks = [];
    private string _status = string.Empty;

    public StudioSettingsModel(ISettingsService settings, Func<IReadOnlyList<DotnetSdk>> sdks)
    {
        _settings = settings;
        _search = Task.Run(sdks);
    }

    public IReadOnlyList<string> Configurations { get; } = Enum.GetNames<BuildConfiguration>();

    public IReadOnlyList<string> SbomFormats { get; } = Enum.GetNames<SbomFormat>();

    public IReadOnlyList<string> ExplorerTabs { get; } = Enum.GetNames<DevelopmentStudioDialog.ExplorerMode>();

    public IReadOnlyList<string> OutputTabs { get; } = Enum.GetNames<DevelopmentStudioDialog.OutputTab>();

    public IReadOnlyList<string> Sdks
    {
        get => _sdks;
        private set
        {
            _sdks = value;
            OnPropertyChanged(nameof(Sdks));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public string Configuration
    {
        get => Read(StudioSettings.BuildConfigurationKey, Configurations);
        set => Write(StudioSettings.BuildConfigurationKey, value);
    }

    public string SbomFormat
    {
        get => Read(StudioSettings.SbomFormatKey, SbomFormats);
        set => Write(StudioSettings.SbomFormatKey, value);
    }

    public string ExplorerTab
    {
        get => Read(StudioSettings.ExplorerModeKey, ExplorerTabs);
        set => Write(StudioSettings.ExplorerModeKey, value);
    }

    public string OutputTab
    {
        get => Read(StudioSettings.OutputTabKey, OutputTabs);
        set => Write(StudioSettings.OutputTabKey, value);
    }

    public string Sdk
    {
        get => StudioSettings.ReadSdk(_settings, _found) is { } sdk ? Text(sdk) : Sdks.FirstOrDefault() ?? string.Empty;
        set
        {
            if (_found.FirstOrDefault(sdk => Text(sdk) == value) is { } chosen)
            {
                StudioSettings.WriteSdk(_settings, chosen);
                OnPropertyChanged(nameof(Sdk));
            }
        }
    }

    public bool AutoBuildTest
    {
        get => !bool.TryParse(_settings.Get(StudioSettings.AutoBuildTestKey), out var stored) || stored;
        set => Write(StudioSettings.AutoBuildTestKey, value.ToString());
    }

    public void RestoreLayout()
    {
        _settings.Set(StudioSettings.LayoutKey, StudioPanelLayout.Default().Serialize());
        Status = "The default layout is restored.";
    }

    public void ForgetDurations()
    {
        _settings.Set(StudioSettings.AnalysisDurationsKey, StudioSettings.EncodeDurations(new Dictionary<string, double>()));
        Status = "The analysis time estimates are forgotten.";
    }

    public void Tick()
    {
        if (_search is not { IsCompleted: true } searched)
        {
            return;
        }
        _search = null;
        _found = searched.IsCompletedSuccessfully ? searched.Result : [];
        Sdks = [.. _found.Select(Text)];
        OnPropertyChanged(nameof(Sdk));
    }

    private static string Text(DotnetSdk sdk) => $"{sdk.Version}  {sdk.Root}";

    private string Read(string key, IReadOnlyList<string> choices) =>
        _settings.Get(key) is { } stored && choices.Contains(stored) ? stored : choices[0];

    private void Write(string key, string? value)
    {
        if (value is not null)
        {
            _settings.Set(key, value);
            OnPropertyChanged(string.Empty);
        }
    }
}

public sealed record FolderRow(string Path, string Name, bool IsFolder)
{
    public override string ToString() => IsFolder ? Name + "/" : Name;
}

/// <summary>Open solution: the folders and the solution files of one folder; a folder is entered, a solution is chosen.</summary>
public sealed class OpenSolutionModel : ObservableModel
{
    public const string Footer = "Enter open  Backspace up  Esc close";

    private IReadOnlyList<FolderRow> _rows = [];
    private FolderRow? _current;
    private string _folder = string.Empty;
    private Task<IReadOnlyList<FolderRow>>? _list;

    public OpenSolutionModel(string folder) => Open(Path.GetFullPath(folder));

    public string Folder { get => _folder; private set => Set(ref _folder, value); }

    public IReadOnlyList<FolderRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public FolderRow? Current { get => _current; set => Set(ref _current, value); }

    public void Open(string folder)
    {
        Folder = folder;
        _list = Task.Run<IReadOnlyList<FolderRow>>(() =>
        [
            .. Directory.EnumerateDirectories(folder).Where(path => !Path.GetFileName(path).StartsWith('.'))
                .Order(StringComparer.OrdinalIgnoreCase).Select(path => new FolderRow(path, Path.GetFileName(path), true)),
            .. Directory.EnumerateFiles(folder)
                .Where(path => Path.GetExtension(path) is ".sln" or ".slnx")
                .Order(StringComparer.OrdinalIgnoreCase).Select(path => new FolderRow(path, Path.GetFileName(path), false)),
        ]);
    }

    public void Up()
    {
        if (Path.GetDirectoryName(Folder) is { } parent)
        {
            Open(parent);
        }
    }

    public void Tick()
    {
        if (_list is { IsCompleted: true } listed)
        {
            _list = null;
            Rows = listed.IsCompletedSuccessfully ? listed.Result : [];
            _current = Rows.FirstOrDefault();
            OnPropertyChanged(nameof(Current));
        }
    }
}
