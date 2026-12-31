using iConsole.Localization;
using iTerminal.Application.AI;
using Microsoft.Extensions.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A tool in the tools list.</summary>
public sealed record AiToolRow(AiToolInfo Tool)
{
    public override string ToString() =>
        AiText.Printable($"{(Tool.Enabled ? "[x]" : "[ ]")} {Tool.Name,-32} {Tool.Source,-10} {Tool.Description}");
}

/// <summary>
/// Every tool that was found, turned on or off for all AI models. Finding them connects the MCP servers, on a task of its
/// own whose result lands in <see cref="Tick"/>.
/// </summary>
public sealed class AiToolsModel : ObservableModel, IDisposable
{
    private readonly IAiExtensionsStore _store;
    private readonly CancellationTokenSource _cancellation = new();
    private Task<AiToolList>? _finding;
    private IReadOnlyList<AiToolRow> _rows = [];
    private AiToolRow? _current;
    private string _status = string.Empty;

    public AiToolsModel(IAiExtensionsStore store, IAiExtensions extensions, IReadOnlyList<AITool> builtIn)
    {
        _store = store;
        Status = UiText.Get("AiExt.Finding", "Looking for tools...");
        CancellationToken token = _cancellation.Token;
        _finding = Task.Run(() => extensions.DiscoverAsync(builtIn, token), token);
    }

    public IReadOnlyList<AiToolRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public AiToolRow? Current
    {
        get => _current;
        set
        {
            _current = value;
            OnPropertyChanged(nameof(Current));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public void Tick()
    {
        if (_finding is not { IsCompleted: true } done)
        {
            return;
        }

        _finding = null;
        if (done.IsCompletedSuccessfully)
        {
            Rows = [.. done.Result.Tools.Select(t => new AiToolRow(t))];
            Current = Rows.Count == 0 ? null : Rows[0];
            Status = string.Join("; ", done.Result.Problems);
        }
        else if (done.Exception is { } failure)
        {
            Status = failure.GetBaseException().Message;
        }
    }

    public void Toggle()
    {
        if (_current is not { } row)
        {
            return;
        }

        if (_store.IsCorrupt)
        {
            Status = UiText.Get("AiExt.Corrupt", "The stored configuration cannot be read; a change replaces it.");
            return;
        }

        bool on = !row.Tool.Enabled;
        AiExtensionsConfig user = _store.ReadUser();
        _store.Save(user with
        {
            States = new Dictionary<string, bool>(user.States, StringComparer.Ordinal) { [AiExtensionsConfig.ToolKey(row.Tool.Key)] = on },
        });
        var changed = new AiToolRow(row.Tool with { Enabled = on });
        Rows = [.. _rows.Select(r => r == row ? changed : r)];
        Current = changed;
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
    }
}
