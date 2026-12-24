using iTerminal.Application.DevelopmentStudio.Copilot.Catalog;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>What creating a skill or agent did: the file it is at (null when none was made) and the message the manager shows.</summary>
public sealed record CopilotCreation(string? Path, string Message);

/// <summary>One skill or custom agent the manager lists: its file, whether it is on, and what the editor's checks say of it.</summary>
/// <param name="Problem">The first problem the checks find in the file; empty when the file is complete.</param>
public sealed record CopilotManagerRow(CopilotDefinitionKind Kind, string Name, string Description, string Path, bool Enabled, bool IsDefaultAgent, string Problem)
{
    public override string ToString()
    {
        string state = Kind == CopilotDefinitionKind.Skill
            ? (Enabled ? "on " : "off")
            : (IsDefaultAgent ? "dflt" : "    ");
        string flag = Problem.Length == 0 ? " " : "!";
        return $"{flag} {(Kind == CopilotDefinitionKind.Skill ? "skill" : "agent"),-5}  {state}  {Name,-24} {Description}";
    }
}

/// <summary>
/// The skills and custom agents of the Copilot settings' folders: switch a skill on or off, make an agent the default, create one from
/// its template, delete one after a y, and open its file in the editor. A file's first problem is shown as the row is selected.
/// </summary>
public sealed class CopilotManagerModel : ObservableModel
{
    public const string Footer = "Enter edit  Space on/off or default  N new skill  A new agent  Del delete  R reload  Esc close";

    private readonly ISettingsService _settings;
    private readonly CopilotSessionManager _sessions;
    private IReadOnlyList<CopilotManagerRow> _rows = [];
    private CopilotManagerRow? _current;
    private CopilotManagerRow? _removing;
    private string _status = "Reading the skills and agents…";
    private Task<IReadOnlyList<CopilotManagerRow>>? _list;
    private Task? _change;

    public CopilotManagerModel(ISettingsService settings, CopilotSessionManager sessions)
    {
        _settings = settings;
        _sessions = sessions;
        Refresh();
    }

    public IReadOnlyList<CopilotManagerRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public CopilotManagerRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _removing is not null;

    /// <summary>Shows a line on the status line; called from the dialog, on its own thread.</summary>
    public void Say(string message) => Status = message;

    /// <summary>Space: switches the skill on or off, or makes the agent the default for new sessions (or clears it).</summary>
    public void Toggle()
    {
        if (Current is not { } row || _change is not null)
        {
            return;
        }

        if (row.Kind == CopilotDefinitionKind.Skill)
        {
            bool enable = !row.Enabled;
            Status = $"{(enable ? "Turning on" : "Turning off")} {row.Name}…";
            _change = Task.Run(() => _sessions.SetSkillEnabledAsync(row.Name, enable));
        }
        else
        {
            string next = row.IsDefaultAgent ? string.Empty : row.Name;
            Status = next.Length == 0 ? "Clearing the default agent…" : $"{row.Name} is the default agent from the next session.";
            _change = Task.Run(() => CopilotSettings.WriteDefaultAgent(_settings, next));
        }
    }

    /// <summary>
    /// Creates a skill's folder and its <c>SKILL.md</c>, or an agent's <c>*.agent.md</c>, from the template in the first folder of its
    /// kind. The result is the file, or the reason it was not created; the dialog shows that reason on its own thread.
    /// </summary>
    public Task<CopilotCreation> CreateAsync(CopilotDefinitionKind kind, string name) => Task.Run(() => Create(kind, name.Trim()));

    /// <summary>Asks, with a y/n, before the current skill's folder or agent's file is deleted.</summary>
    public void AskDelete()
    {
        if (Current is not { } row)
        {
            return;
        }

        _removing = row;
        Status = row.Kind == CopilotDefinitionKind.Skill
            ? $"Delete the skill {row.Name} and its folder? (y/n)"
            : $"Delete the agent {row.Name}? (y/n)";
    }

    public void Answer(bool yes)
    {
        var row = _removing;
        _removing = null;
        if (!yes || row is null || _change is not null)
        {
            Status = "Nothing was deleted.";
            return;
        }

        Status = "Deleting…";
        _change = Task.Run(() => Delete(row));
    }

    /// <summary>Reads the folders again: after an edit, a new file or a deletion.</summary>
    public void Refresh()
    {
        CopilotOptions options = CopilotSettings.Read(_settings);
        _list = Task.Run<IReadOnlyList<CopilotManagerRow>>(() => Read(options));
    }

    /// <summary>Moves the results of the background work into the list; called from the dialog's idle pass.</summary>
    public void Tick()
    {
        if (_change is { IsCompleted: true } changed)
        {
            _change = null;
            if (changed.IsCompletedSuccessfully)
            {
                Refresh();
            }
            else
            {
                Status = changed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }

        if (_list is { IsCompleted: true } listed)
        {
            _list = null;
            if (listed.IsCompletedSuccessfully)
            {
                Rows = listed.Result;
                Current = Current is { } before ? Rows.FirstOrDefault(row => row.Path == before.Path) ?? Rows.FirstOrDefault() : Rows.FirstOrDefault();
                Status = Current?.Problem is { Length: > 0 } problem ? problem : Rows.Count == 0 ? NoFolderMessage() : $"{Rows.Count} skills and agents.";
            }
            else
            {
                Status = listed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
    }

    private IReadOnlyList<CopilotManagerRow> Read(CopilotOptions options)
    {
        var disabled = options.Disabled.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var skills = CopilotCatalog.Skills(options.SkillFolders)
            .Select(definition => new CopilotManagerRow(CopilotDefinitionKind.Skill, definition.Name, definition.Description, definition.Path,
                !disabled.Contains(definition.Name), IsDefaultAgent: false, Problem(definition.Path, CopilotDefinitionKind.Skill)));
        var agents = CopilotCatalog.Agents(options.AgentFolders)
            .Select(definition => new CopilotManagerRow(CopilotDefinitionKind.Agent, definition.Name, definition.Description, definition.Path,
                Enabled: true, IsDefaultAgent: definition.Name.Equals(options.DefaultAgent, StringComparison.OrdinalIgnoreCase), Problem(definition.Path, CopilotDefinitionKind.Agent)));
        return [.. skills, .. agents];
    }

    /// <summary>The first problem the checks find in the file, or empty. A file that cannot be read says so.</summary>
    private static string Problem(string path, CopilotDefinitionKind kind)
    {
        try
        {
            return CopilotAuthoring.Check(File.ReadAllText(path), kind).FirstOrDefault() ?? string.Empty;
        }
        catch (IOException exception)
        {
            return exception.Message;
        }
        catch (UnauthorizedAccessException exception)
        {
            return exception.Message;
        }
    }

    private CopilotCreation Create(CopilotDefinitionKind kind, string name)
    {
        if (!CopilotAuthoring.IsValidName(name))
        {
            return new CopilotCreation(null, "A name is letters, digits, - or _, starting with a letter or digit.");
        }

        CopilotOptions options = CopilotSettings.Read(_settings);
        IReadOnlyList<string> folders = kind == CopilotDefinitionKind.Skill ? options.SkillFolders : options.AgentFolders;
        if (folders.Count == 0)
        {
            return new CopilotCreation(null, NoFolderMessage());
        }

        string folder = folders[0];
        string path = kind == CopilotDefinitionKind.Skill
            ? Path.Combine(folder, name, "SKILL.md")
            : Path.Combine(folder, $"{name}.agent.md");
        if (File.Exists(path))
        {
            return new CopilotCreation(path, $"{path} already exists; opened for editing.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, kind == CopilotDefinitionKind.Skill ? CopilotAuthoring.SkillTemplate(name) : CopilotAuthoring.AgentTemplate(name));
        return new CopilotCreation(path, $"Created {name}.");
    }

    private void Delete(CopilotManagerRow row)
    {
        CopilotOptions options = CopilotSettings.Read(_settings);
        if (row.Kind == CopilotDefinitionKind.Skill)
        {
            // Only a folder directly inside one of the skill folders is removed: a skill never reaches beyond the folder it lives in.
            string folder = Path.GetFullPath(Path.GetDirectoryName(row.Path)!);
            string parent = Path.GetDirectoryName(folder)!.TrimEnd(Path.DirectorySeparatorChar);
            if (!options.SkillFolders.Any(skills => string.Equals(parent, Path.GetFullPath(skills).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"{row.Name} is not in a skill folder of the settings, so it is not removed.");
            }

            Directory.Delete(folder, recursive: true);
        }
        else
        {
            File.Delete(row.Path);
            if (row.IsDefaultAgent)
            {
                CopilotSettings.WriteDefaultAgent(_settings, string.Empty);
            }
        }
    }

    private string NoFolderMessage() => "No folder is set: add a skill or agent folder in the Copilot settings (Ctrl+,) first.";
}
