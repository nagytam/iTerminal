using iTerminal.Application.Services.SoftwareUpdates;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One pending update: the name, the version change when the source reports one, and where it comes from.</summary>
public sealed record UpdateRow(SoftwareUpdate Update)
{
    public override string ToString()
    {
        var change = Update.CurrentVersion.Length > 0 && Update.NewVersion.Length > 0
            ? $"{Update.CurrentVersion} -> {Update.NewVersion}"
            : Update.NewVersion;
        return change.Length == 0 ? $"{Update.Name}  [{Update.Source}]" : $"{Update.Name}  {change}  [{Update.Source}]";
    }
}

/// <summary>
/// Tools > Software updates: the operating system's pending updates. The list is read when the dialog opens and on F5; Enter installs them
/// all, after a y, through the system's own tool. The check and the install run on their own tasks and land in <see cref="Tick"/>.
/// </summary>
public sealed class SoftwareUpdatesModel(ISoftwareUpdateService service) : ObservableModel
{
    public const string Footer = "Enter install all  F5 check again  Esc close";

    private IReadOnlyList<UpdateRow> _rows = [];
    private string _headline = string.Empty;
    private string _note = string.Empty;
    private string _result = string.Empty;
    private Task<SoftwareUpdateCheck>? _check;
    private Task<SoftwareUpdateResult>? _install;
    private bool _asking;

    public IReadOnlyList<UpdateRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public string Headline
    {
        get => _headline;
        private set => Set(ref _headline, value);
    }

    /// <summary>A pending restart, and updates the source lists but does not install yet.</summary>
    public string Note
    {
        get => _note;
        private set => Set(ref _note, value);
    }

    public string Result
    {
        get => _result;
        private set => Set(ref _result, value);
    }

    public bool IsAsking => _asking;

    public void Check()
    {
        if (!service.IsSupported)
        {
            Headline = "No supported update service was found on this system.";
            return;
        }
        if (_install is not null)
        {
            return;
        }
        Headline = $"Checking {service.DisplayName} for updates…";
        Rows = [];
        Note = string.Empty;
        _check = Task.Run(() => service.CheckAsync(CancellationToken.None));
    }

    /// <summary>Enter: asks before installing. Nothing while a check or an install runs, or when nothing is listed.</summary>
    public void AskInstall()
    {
        if (_check is not null || _install is not null || _rows.Count == 0)
        {
            return;
        }
        _asking = true;
        Result = $"Install {_rows.Count} update{(_rows.Count == 1 ? string.Empty : "s")} with {service.DisplayName}? (y/n)";
    }

    public void Answer(bool yes)
    {
        if (!_asking)
        {
            return;
        }
        _asking = false;
        if (!yes)
        {
            Result = "Nothing was installed.";
            return;
        }
        Result = $"Installing with {service.DisplayName}…";
        _install = Task.Run(() => service.InstallAsync(CancellationToken.None));
    }

    public void Tick()
    {
        if (_check is { IsCompleted: true } done)
        {
            _check = null;
            var check = done.IsFaulted ? SoftwareUpdateCheck.Fail(done.Exception?.GetBaseException().Message ?? "failed") : done.Result;
            Rows = [.. check.Updates.Select(update => new UpdateRow(update))];
            Headline = !check.Success ? $"The check failed: {check.Error}"
                : check.Updates.Count == 0 ? $"{service.DisplayName}: the system is up to date."
                : $"{service.DisplayName}: {check.Updates.Count} update(s) waiting to be installed.";
            Note = string.Join("  ", new[]
            {
                check.RestartPending ? "A restart is needed to finish the updates already installed." : string.Empty,
                check.Deferred.Count > 0 ? $"{check.Deferred.Count} more are not installed by the upgrade yet." : string.Empty,
            }.Where(text => text.Length > 0));
        }
        if (_install is { IsCompleted: true } installed)
        {
            _install = null;
            Result = installed.IsFaulted ? installed.Exception?.GetBaseException().Message ?? "The install failed." : installed.Result.Message;
            // A finished install changed the list; a started one has not finished yet.
            if (service.InstallFinishesInline)
            {
                Check();
            }
        }
    }
}
