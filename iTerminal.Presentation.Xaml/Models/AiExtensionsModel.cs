using iConsole.Localization;
using iTerminal.Application.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A row of the MCP and skills list: a server or a skill folder.</summary>
public sealed record AiExtensionRow(AiMcpServer? Server, AiSkillFolder? Folder)
{
    public override string ToString()
    {
        bool enabled = Server?.Enabled ?? Folder!.Enabled;
        string mark = enabled ? "[x]" : "[ ]";
        return Server is { } server
            ? $"{mark} MCP    {server.Name,-20} {(server.Transport == AiMcpTransport.Http ? server.Url : $"{server.Command} {server.Arguments}")}"
            : $"{mark} Skills {Folder!.Path}";
    }
}

/// <summary>
/// The MCP servers and skill folders of the AI models. Every change is saved at once; over a stored value that cannot be
/// read, only after the person has agreed to replace it. A connection test runs on its own task and lands in <see cref="Tick"/>.
/// </summary>
public sealed class AiExtensionsModel : ObservableModel, IDisposable
{
    private readonly IAiExtensionsStore _store;
    private readonly IAiExtensions _extensions;
    private readonly CancellationTokenSource _cancellation = new();
    private IReadOnlyList<AiExtensionRow> _rows = [];
    private AiExtensionRow? _current;
    private string _status = string.Empty;
    private Func<AiExtensionsConfig, AiExtensionsConfig>? _replacing;
    private AiExtensionRow? _deleting;
    private Task<string>? _test;

    public AiExtensionsModel(IAiExtensionsStore store, IAiExtensions extensions)
    {
        _store = store;
        _extensions = extensions;
        Show(_store.Read(), null);
        if (_store.IsCorrupt)
        {
            Status = UiText.Get("AiExt.Corrupt", "The stored configuration cannot be read; a change replaces it.");
        }
    }

    public IReadOnlyList<AiExtensionRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public AiExtensionRow? Current
    {
        get => _current;
        set
        {
            _current = value;
            OnPropertyChanged(nameof(Current));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>True while a y/n question is in the status line.</summary>
    public bool IsAsking => _deleting is not null || _replacing is not null;

    public AiExtensionsConfig Config => _store.Read();

    /// <summary>Why the server cannot be saved in place of <paramref name="previous"/>, or null after saving it.</summary>
    public string? SaveServer(AiMcpServer server, AiMcpServer? previous)
    {
        if (server.Validate(Config.Servers.Where(s => s != previous).Select(s => s.Name)) is { } problem)
        {
            return problem;
        }

        Change(config => config with { Servers = Replace(config.Servers, previous, server) });
        return null;
    }

    public void SaveFolder(string path, AiSkillFolder? previous)
    {
        string trimmed = path.Trim();
        if (trimmed.Length == 0)
        {
            return;
        }

        var folder = new AiSkillFolder(trimmed, previous?.Enabled ?? true);
        Change(config => config with { SkillFolders = Replace(config.SkillFolders, previous, folder) });
    }

    public void Toggle()
    {
        if (_current is { Server: { } server })
        {
            Change(config => config with { Servers = Replace(config.Servers, server, server with { Enabled = !server.Enabled }) });
        }
        else if (_current is { Folder: { } folder })
        {
            Change(config => config with { SkillFolders = Replace(config.SkillFolders, folder, folder with { Enabled = !folder.Enabled }) });
        }
    }

    public void AskDelete()
    {
        if (_current is not { } row)
        {
            return;
        }

        _deleting = row;
        Status = string.Format(UiText.Get("Prompt.DeleteNamed", "Delete \"{0}\"? (y/n)"), row.Server?.Name ?? row.Folder!.Path);
    }

    public void Answer(bool yes)
    {
        AiExtensionRow? deleting = _deleting;
        Func<AiExtensionsConfig, AiExtensionsConfig>? replacing = _replacing;
        _deleting = null;
        _replacing = null;
        Status = string.Empty;
        if (!yes)
        {
            return;
        }

        if (replacing is not null)
        {
            Apply(replacing);
        }
        else if (deleting is not null)
        {
            Change(config => new AiExtensionsConfig(
                [.. config.Servers.Where(s => s != deleting.Server)],
                [.. config.SkillFolders.Where(f => f != deleting.Folder)]));
        }
    }

    public void Test()
    {
        if (_current?.Server is not { } server || _test is not null)
        {
            return;
        }

        Status = string.Format(UiText.Get("AiExt.Testing", "{0}: connecting..."), server.Name);
        CancellationToken token = _cancellation.Token;
        _test = Task.Run(() => _extensions.TestAsync(server, token), token);
    }

    public void Tick()
    {
        if (_test is not { IsCompleted: true } done)
        {
            return;
        }

        _test = null;
        if (done.IsCompletedSuccessfully)
        {
            Status = done.Result;
        }
        else if (done.Exception is { } failure)
        {
            Status = failure.GetBaseException().Message;
        }
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    private void Change(Func<AiExtensionsConfig, AiExtensionsConfig> change)
    {
        if (_store.IsCorrupt)
        {
            _replacing = change;
            Status = UiText.Get("AiExt.ReplaceCorrupt", "Replace the unreadable stored configuration? (y/n)");
            return;
        }

        Apply(change);
    }

    private void Apply(Func<AiExtensionsConfig, AiExtensionsConfig> change)
    {
        int at = _current is null ? 0 : Math.Max(0, _rows.ToList().IndexOf(_current));
        AiExtensionsConfig config = change(_store.Read());
        _store.Save(config);
        _extensions.Refresh();
        Show(config, at);
    }

    private void Show(AiExtensionsConfig config, int? at)
    {
        Rows = [.. config.Servers.Select(s => new AiExtensionRow(s, null)), .. config.SkillFolders.Select(f => new AiExtensionRow(null, f))];
        Current = Rows.Count == 0 ? null : Rows[Math.Clamp(at ?? 0, 0, Rows.Count - 1)];
    }

    private static List<T> Replace<T>(IReadOnlyList<T> items, T? previous, T item)
        where T : class
    {
        var list = items.ToList();
        int index = previous is null ? -1 : list.IndexOf(previous);
        if (index < 0)
        {
            list.Add(item);
        }
        else
        {
            list[index] = item;
        }

        return list;
    }
}
