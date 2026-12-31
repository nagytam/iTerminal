using iConsole.Localization;
using iTerminal.Application.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// A row of the list: a server, a skill folder, an agent folder or an agent. <see cref="FromFile"/> marks one that
/// <c>appSettings.json</c> gives, which can be turned off or replaced but not deleted.
/// </summary>
public sealed record AiExtensionRow(AiMcpServer? Server, AiSkillFolder? Folder, AiAgentFolder? AgentFolder = null, AiAgentDefinition? Agent = null, bool FromFile = false)
{
    public bool IsEnabled => Server?.Enabled ?? Folder?.Enabled ?? AgentFolder?.Enabled ?? Agent!.Enabled;

    public string Name => Server?.Name ?? Folder?.Path ?? AgentFolder?.Path ?? Agent!.Name;

    public override string ToString()
    {
        string mark = IsEnabled ? "[x]" : "[ ]";
        string from = FromFile ? " (appSettings.json)" : string.Empty;
        return AiText.Printable(this switch
        {
            { Server: { } server } => $"{mark} MCP    {server.Name,-20} {(server.Transport == AiMcpTransport.Http ? server.Url : $"{server.Command} {server.Arguments}")}{from}",
            { Folder: not null } => $"{mark} Skills {Name}{from}",
            { AgentFolder: not null } => $"{mark} Agents {Name}{from}",
            _ => $"{mark} Agent  {Name,-20} {Agent!.Description}{from}",
        });
    }
}

/// <summary>
/// The MCP servers, skill folders and agents of the AI models. Every change is saved at once; over a stored value that cannot be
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

        IReadOnlyDictionary<string, bool> inEffect = Config.States;
        Change(user => user with
        {
            Servers = Replace(user.Servers, previous, server),
            States = Renamed(With(user.States, AiExtensionsConfig.ServerKey(server.Name), null), inEffect, previous?.Name, server.Name),
        });
        return null;
    }

    /// <summary>Why the agent cannot be saved in place of <paramref name="previous"/>, or null after saving it.</summary>
    public string? SaveAgent(AiAgentDefinition agent, AiAgentDefinition? previous)
    {
        if (!AiAgentDefinition.IsValidName(agent.Name))
        {
            return UiText.Get("AiExt.AgentName", "An agent name uses letters, digits, '_' and '-', at most 64.");
        }

        if (agent.Description.Length == 0)
        {
            return UiText.Get("AiExt.AgentDescription", "An agent needs a description: the model picks it by that.");
        }

        if (Config.Agents.Any(a => a != previous && a.Name.Equals(agent.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return UiText.Get("AiExt.AgentTaken", "another agent or tool already has that name");
        }

        Change(user => user with
        {
            Agents = Replace(user.Agents, previous, agent),
            States = With(user.States, AiExtensionsConfig.AgentKey(agent.Name), null),
        });
        return null;
    }

    public void SaveFolder(string path, AiSkillFolder? previous)
    {
        if (FullPath(path) is not { } full)
        {
            return;
        }

        var folder = new AiSkillFolder(full, previous?.Enabled ?? true);
        Change(user => user with
        {
            SkillFolders = Replace(user.SkillFolders, previous, folder),
            States = With(user.States, AiExtensionsConfig.SkillFolderKey(full), null),
        });
    }

    public void SaveAgentFolder(string path, AiAgentFolder? previous)
    {
        if (FullPath(path) is not { } full)
        {
            return;
        }

        var folder = new AiAgentFolder(full, previous?.Enabled ?? true);
        Change(user => user with
        {
            AgentFolders = Replace(user.AgentFolders, previous, folder),
            States = With(user.States, AiExtensionsConfig.AgentFolderKey(full), null),
        });
    }

    /// <summary>A file's entry is turned on or off by a state of its own, so that later edits of the file still count.</summary>
    public void Toggle()
    {
        if (_current is not { } row)
        {
            return;
        }

        bool on = !row.IsEnabled;
        if (row.FromFile)
        {
            string key = row switch
            {
                { Server: not null } => AiExtensionsConfig.ServerKey(row.Name),
                { Folder: not null } => AiExtensionsConfig.SkillFolderKey(row.Name),
                { AgentFolder: not null } => AiExtensionsConfig.AgentFolderKey(row.Name),
                _ => AiExtensionsConfig.AgentKey(row.Name),
            };
            Change(user => user with { States = With(user.States, key, on) });
        }
        else if (row.Server is { } server)
        {
            Change(user => user with { Servers = Replace(user.Servers, server, server with { Enabled = on }) });
        }
        else if (row.Folder is { } folder)
        {
            Change(user => user with { SkillFolders = Replace(user.SkillFolders, folder, folder with { Enabled = on }) });
        }
        else if (row.AgentFolder is { } agents)
        {
            Change(user => user with { AgentFolders = Replace(user.AgentFolders, agents, agents with { Enabled = on }) });
        }
        else if (row.Agent is { } agent)
        {
            Change(user => user with { Agents = Replace(user.Agents, agent, agent with { Enabled = on }) });
        }
    }

    public void AskDelete()
    {
        if (_current is not { } row)
        {
            return;
        }

        if (row.FromFile)
        {
            Status = UiText.Get("AiExt.FromFile", "Defined in appSettings.json; Space turns it off.");
            return;
        }

        _deleting = row;
        Status = string.Format(UiText.Get("Prompt.DeleteNamed", "Delete \"{0}\"? (y/n)"), row.Name);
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
            Change(user => user with
            {
                Servers = [.. user.Servers.Where(s => s != deleting.Server)],
                SkillFolders = [.. user.SkillFolders.Where(f => f != deleting.Folder)],
                AgentFolders = [.. user.AgentFolders.Where(f => f != deleting.AgentFolder)],
                Agents = [.. user.Agents.Where(a => a != deleting.Agent)],
            });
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
        _store.Save(change(_store.ReadUser()));
        _extensions.Refresh();
        Show(_store.Read(), at);
    }

    private void Show(AiExtensionsConfig config, int? at)
    {
        AiExtensionsConfig user = _store.ReadUser();
        StringComparer names = StringComparer.OrdinalIgnoreCase;
        Rows =
        [
            .. config.Servers.Select(s => new AiExtensionRow(s, null, FromFile: !user.Servers.Any(u => names.Equals(u.Name, s.Name)))),
            .. config.SkillFolders.Select(f => new AiExtensionRow(null, f, FromFile: !user.SkillFolders.Any(u => u.Path == f.Path))),
            .. config.AgentFolders.Select(f => new AiExtensionRow(null, null, f, FromFile: !user.AgentFolders.Any(u => u.Path == f.Path))),
            .. config.Agents.Select(a => new AiExtensionRow(null, null, Agent: a, FromFile: !user.Agents.Any(u => names.Equals(u.Name, a.Name)))),
        ];
        Current = Rows.Count == 0 ? null : Rows[Math.Clamp(at ?? 0, 0, Rows.Count - 1)];
    }

    /// <summary>The path trimmed, or null, with the reason in the status line, when it cannot be kept.</summary>
    private string? FullPath(string path)
    {
        string trimmed = path.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (!AiPaths.IsFull(trimmed))
        {
            Status = AiPaths.UseFullPath;
            return null;
        }

        return trimmed;
    }

    private static Dictionary<string, bool> With(IReadOnlyDictionary<string, bool> states, string key, bool? value)
    {
        var changed = new Dictionary<string, bool>(states, StringComparer.Ordinal);
        if (value is { } on)
        {
            changed[key] = on;
        }
        else
        {
            changed.Remove(key);
        }

        return changed;
    }

    /// <summary>A renamed server's tools stay off under the new name.</summary>
    private static Dictionary<string, bool> Renamed(
        Dictionary<string, bool> states, IReadOnlyDictionary<string, bool> inEffect, string? from, string to)
    {
        if (from is null || from == to)
        {
            return states;
        }

        string prefix = AiExtensionsConfig.ToolKey(AiExtensionsConfig.McpTool(from, string.Empty));
        foreach ((string key, bool on) in inEffect.Where(s => s.Key.StartsWith(prefix, StringComparison.Ordinal)))
        {
            states.Remove(key);
            states[AiExtensionsConfig.ToolKey(AiExtensionsConfig.McpTool(to, key[prefix.Length..]))] = on;
        }

        return states;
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
