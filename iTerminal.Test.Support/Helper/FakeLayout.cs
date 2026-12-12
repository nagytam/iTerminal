using iTerminal.Domain.Data;
using iTerminal.Infrastructure.Services.Workspaces;
using iTerminal.Domain.Model.Workspaces;
using iTerminal.Application.Services.Workspaces;
using iTerminal.Core.Test.Helper;

namespace iTerminal.Core.Test.Services.Workspaces;

internal sealed class FakeLayout : IWorkspaceLayoutService
{
    public WorkspaceLayout Current { get; set; } = new(@"file://C:\work\app", @"file://C:\work\docs", "AsListed", "Name", WorkspaceBar.Ai, "LeftPanel");
    public List<WorkspaceLayout> Applied { get; } = [];
    public List<string> Problems { get; } = [];

    public WorkspaceLayout Capture() => Current;

    public Task<IReadOnlyList<string>> ApplyAsync(WorkspaceLayout layout)
    {
        Applied.Add(layout);
        Current = layout;
        return Task.FromResult<IReadOnlyList<string>>([.. Problems]);
    }
}
