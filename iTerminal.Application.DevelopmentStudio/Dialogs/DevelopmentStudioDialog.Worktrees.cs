using iConsole.Localization;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>
/// The Worktrees explorer (F6 cycles to it): the git worktrees of the studio's repository, each with the chat session working in it
/// when one is open. It stays in step with the chat sessions: a session the chat starts shows up here, and a worktree removed here
/// closes its session. The sessions are read through their manager's version, polled from <see cref="OnIdle"/>, so no worker touches the rows.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Enter opens the chat of the worktree under the cursor: the session already working there, or a new session in it.</item>
/// <item>Del removes the worktree after a y/n in the footer. Git refuses a worktree with changes in it, and the refusal is shown.</item>
/// <item>The repository's main working tree is listed but cannot be removed.</item>
/// </list>
/// </remarks>
public partial class DevelopmentStudioDialog
{
    private IReadOnlyList<GitWorktree> _worktrees = [];
    private string? _repositoryRoot;
    private bool _worktreesBuilt;
    private bool _worktreesLoading;
    private int _worktreesGeneration;
    private int _seenSessionVersion = -1;

    /// <summary>Starts the read of the worktrees when the explorer shows them for the first time.</summary>
    private void LoadWorktreesIfNeeded()
    {
        if (!_worktreesBuilt && !_worktreesLoading) _ = LoadWorktreesAsync();
    }

    /// <summary>Re-reads the worktrees when the chat sessions have been opened or closed since the last read.</summary>
    private void ApplySessionChanges()
    {
        if (_explorerMode != ExplorerMode.Worktrees || _copilotSessions.Version == _seenSessionVersion) return;
        _ = LoadWorktreesAsync();
    }

    /// <summary>
    /// Reads the repository's worktrees with git and lists them. A read that starts while another is running supersedes it, and a
    /// result for a superseded read is dropped, so the rows never show a worktree list from before the last change.
    /// </summary>
    private async Task LoadWorktreesAsync()
    {
        int generation = ++_worktreesGeneration;
        _worktreesLoading = true;
        _seenSessionVersion = _copilotSessions.Version;
        string folder = string.IsNullOrEmpty(Folder) ? Environment.CurrentDirectory : Folder;
        try
        {
            string? root = await _worktreeService.FindRepositoryRootAsync(folder, CancellationToken.None);
            IReadOnlyList<GitWorktree> list = root is null ? [] : await _worktreeService.ListAsync(root, CancellationToken.None);
            if (generation != _worktreesGeneration) return;
            _repositoryRoot = root;
            _worktrees = list;
            _worktreesBuilt = true;
        }
        catch (Exception exception)
        {
            if (generation != _worktreesGeneration) return;
            _worktrees = [];
            _worktreesBuilt = true;
            SetStatus(exception.Message, StatusSeverity.Error);
        }
        finally
        {
            if (generation == _worktreesGeneration) _worktreesLoading = false;
        }

        if (generation != _worktreesGeneration) return;
        RebuildExplorer();
        StateHasChanged();
    }

    /// <summary>The Worktrees rows: each worktree's branch and folder, with a mark when a chat session is open in it.</summary>
    private void AddWorktreeRows(List<ExplorerRow> rows)
    {
        if (!_worktreesBuilt)
        {
            rows.Add(new ExplorerRow(UiText.Get("DevelopmentStudio.ReadingWorktrees", "(reading the worktrees...)"), null, null));
            return;
        }

        if (_worktrees.Count == 0)
        {
            rows.Add(new ExplorerRow(UiText.Get("DevelopmentStudio.NoWorktrees", "No git repository here: the chat works in the folder itself."), null, null));
            return;
        }

        foreach (GitWorktree worktree in _worktrees)
        {
            string name = worktree.Branch ?? (worktree.IsDetached ? UiText.Get("DevelopmentStudio.Detached", "detached") : Path.GetFileName(worktree.WorktreePath));
            if (IsSameFolder(worktree.WorktreePath, _repositoryRoot)) name += "  " + UiText.Get("DevelopmentStudio.MainWorktree", "(main)");
            if (_copilotSessions.SessionAtWorktree(worktree.WorktreePath) is not null) name += "  " + UiText.Get("DevelopmentStudio.ChatOpen", "chat open");
            rows.Add(new ExplorerRow(name, null, null, FilePath: worktree.WorktreePath));
        }
    }

    /// <summary>Enter on a worktree row opens its chat: the session already there, or a new one in that worktree.</summary>
    private async Task OpenWorktreeAtCursorAsync()
    {
        GitWorktree? worktree = WorktreeAt(SelectedRow?.FilePath);
        if (worktree is null) return;
        CopilotChatSession session = await _copilotSessions.OpenAtWorktreeAsync(worktree, CancellationToken.None);
        await OpenCopilotChatAsync(session);
    }

    /// <summary>Del on a worktree row removes it, after the user's y in the footer.</summary>
    private void RemoveWorktreeAtCursor()
    {
        GitWorktree? worktree = WorktreeAt(SelectedRow?.FilePath);
        if (worktree is null || _repositoryRoot is null) return;
        if (IsSameFolder(worktree.WorktreePath, _repositoryRoot))
        {
            SetStatus(UiText.Get("DevelopmentStudio.MainWorktreeKept", "The main working tree is not removed."), StatusSeverity.Info);
            return;
        }

        SetStatus(string.Format(UiText.Get("DevelopmentStudio.RemoveWorktreeQuestion", "Remove the worktree {0}? Its changes are lost. y/n"), worktree.WorktreePath), StatusSeverity.Info);
        _awaitingWorktreeRemoval = worktree;
    }

    /// <summary>The y or n answer to the worktree removal question; any other key cancels it.</summary>
    private async Task<bool> AnswerWorktreeRemovalAsync(char answer)
    {
        GitWorktree? worktree = _awaitingWorktreeRemoval;
        _awaitingWorktreeRemoval = null;
        if (worktree is null || _repositoryRoot is null) return false;
        if (char.ToLowerInvariant(answer) != 'y')
        {
            SetStatus(UiText.Get("DevelopmentStudio.RemoveCancelled", "Cancelled."), StatusSeverity.Info);
            return true;
        }

        try
        {
            await _worktreeService.RemoveAsync(_repositoryRoot, worktree.WorktreePath, CancellationToken.None);
            await _copilotSessions.WorktreeRemovedAsync(worktree.WorktreePath);
            SetStatus(string.Format(UiText.Get("DevelopmentStudio.WorktreeRemoved", "Removed {0}."), worktree.WorktreePath), StatusSeverity.Info);
        }
        catch (GitWorktreeException exception)
        {
            SetStatus(exception.Message, StatusSeverity.Error);
        }

        await LoadWorktreesAsync();
        return true;
    }

    private GitWorktree? WorktreeAt(string? path)
    {
        if (path is null) return null;
        return _worktrees.FirstOrDefault(worktree => IsSameFolder(worktree.WorktreePath, path));
    }

    private static bool IsSameFolder(string? left, string? right) =>
        left is not null && right is not null
        && string.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
}
