using System.Collections.Concurrent;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet;
using iTerminal.Application.Services.Sdk;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

public sealed record PackageRow(NuGetPackageUsage Usage)
{
    public override string ToString() =>
        $"{Usage.PackageId,-40} {Usage.ResolvedVersion}{(Usage.LatestVersion is { Length: > 0 } latest && latest != Usage.ResolvedVersion ? $"  → {latest}" : string.Empty)}  ({Path.GetFileNameWithoutExtension(Usage.ProjectPath)})";
}

/// <summary>The NuGet packages of a project or solution: add one (id, then optionally a version) and remove one after a y.</summary>
public sealed class NuGetModel : ObservableModel
{
    public const string Footer = "a add  u update  d remove  Esc close";

    private readonly INuGetPackageService _packages;
    private readonly string _target;
    private IReadOnlyList<PackageRow> _rows = [];
    private PackageRow? _current;
    private string _status = "Reading the packages…";
    private Task<NuGetListing>? _list;
    private Task<int>? _change;
    private PackageRow? _removing;

    public NuGetModel(INuGetPackageService packages, string target)
    {
        _packages = packages;
        _target = target;
        Refresh();
    }

    public IReadOnlyList<PackageRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public PackageRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _removing is not null;

    /// <summary>"Id" or "Id version".</summary>
    public void Add(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var project = _current?.Usage.ProjectPath ?? _packages.ProjectsOf(_target).FirstOrDefault();
        if (parts.Length == 0 || project is null || _change is not null)
        {
            return;
        }
        Status = $"Adding {parts[0]}…";
        _change = Task.Run(() => _packages.AddAsync(project, parts[0], parts.Length > 1 ? parts[1] : null, "dotnet", _ => { }));
    }

    public void Update()
    {
        if (_current?.Usage is { LatestVersion: { Length: > 0 } latest } usage)
        {
            Add($"{usage.PackageId} {latest}");
        }
    }

    public void AskRemove()
    {
        if (_current is { } row)
        {
            _removing = row;
            Status = $"Remove {row.Usage.PackageId}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        var row = _removing;
        _removing = null;
        if (!yes || row is null || _change is not null)
        {
            Status = "Nothing was removed.";
            return;
        }
        Status = $"Removing {row.Usage.PackageId}…";
        _change = Task.Run(() => _packages.RemoveAsync(row.Usage.ProjectPath, row.Usage.PackageId, "dotnet", _ => { }));
    }

    public void Tick()
    {
        if (_change is { IsCompleted: true } changed)
        {
            _change = null;
            if (changed.IsCompletedSuccessfully && changed.Result == 0)
            {
                Refresh();
            }
            else
            {
                Status = changed.Exception?.GetBaseException().Message ?? "The change failed.";
            }
        }
        if (_list is { IsCompleted: true } listed)
        {
            _list = null;
            if (listed.IsCompletedSuccessfully)
            {
                Rows = [.. listed.Result.Packages.Select(usage => new PackageRow(usage))];
                _current = Rows.FirstOrDefault();
                OnPropertyChanged(nameof(Current));
                Status = listed.Result.Problems.Count > 0 ? listed.Result.Problems[0] : $"{Rows.Count} package references.";
            }
            else
            {
                Status = listed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
    }

    private void Refresh()
    {
        Status = "Reading the packages…";
        _list = Task.Run(() => _packages.ListAsync(_target, "dotnet"));
    }
}

public sealed record SdkRow(string Text, AvailableSdk? Available)
{
    public override string ToString() => Text;
}

/// <summary>The installed .NET SDKs and JDKs and the ones that can be downloaded; Enter installs the highlighted one after a y.</summary>
public sealed class SdkModel : ObservableModel, IDisposable
{
    public const string Footer = "Enter install  j/n JDK or .NET  Esc close";

    private readonly ISdkManager _sdks;
    private readonly CancellationTokenSource _closed = new();
    private readonly ConcurrentQueue<string> _progress = new();
    private SdkKind _kind = SdkKind.DotNet;
    private IReadOnlyList<SdkRow> _rows = [];
    private SdkRow? _current;
    private string _status = string.Empty;
    private Task<IReadOnlyList<SdkRow>>? _list;
    private Task<string>? _install;
    private AvailableSdk? _asked;

    public SdkModel(ISdkManager sdks)
    {
        _sdks = sdks;
        Show(SdkKind.DotNet);
    }

    public IReadOnlyList<SdkRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public SdkRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _asked is not null;

    public void Show(SdkKind kind)
    {
        _kind = kind;
        Status = "Looking for downloads…";
        var token = _closed.Token;
        _list = Task.Run<IReadOnlyList<SdkRow>>(async () =>
        {
            var installed = kind == SdkKind.DotNet
                ? _sdks.InstalledDotNetSdks().Select(sdk => new SdkRow($"installed  {sdk.Version}  {sdk.Root}", null))
                : _sdks.InstalledJdks().Select(jdk => new SdkRow($"installed  {jdk.Version}  {jdk.Home}", null));
            var available = await _sdks.ListAvailableAsync(kind, token);
            return [.. installed, .. available.Select(sdk => new SdkRow($"download   {sdk.Version}  {sdk.Channel}{(sdk.IsLatest ? "  (latest)" : string.Empty)}", sdk))];
        }, token);
    }

    public void AskInstall()
    {
        if (_current?.Available is { } sdk && _install is null)
        {
            _asked = sdk;
            Status = $"Download and install {sdk.Version}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        var sdk = _asked;
        _asked = null;
        if (!yes || sdk is null)
        {
            Status = "Nothing was installed.";
            return;
        }
        Status = $"Installing {sdk.Version}…";
        var token = _closed.Token;
        _install = Task.Run(() => _sdks.InstallAsync(sdk, new Progress<string>(_progress.Enqueue), token), token);
    }

    public void Tick()
    {
        while (_progress.TryDequeue(out var line))
        {
            Status = line;
        }
        if (_list is { IsCompleted: true } listed)
        {
            _list = null;
            if (listed.IsCompletedSuccessfully)
            {
                Rows = listed.Result;
                _current = Rows.FirstOrDefault();
                OnPropertyChanged(nameof(Current));
                Status = _kind == SdkKind.DotNet ? ".NET SDKs" : "JDKs";
            }
            else
            {
                Status = listed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
        if (_install is { IsCompleted: true } installed)
        {
            _install = null;
            if (installed.IsCompletedSuccessfully)
            {
                Show(_kind);
            }
            else
            {
                Status = installed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
    }

    public void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
    }
}
