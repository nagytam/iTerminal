using iConsole.Data;
using iTerminal.Domain.Model.ContentModels;

namespace iTerminal.Application.Services.Docker;

/// <summary>What can be done to a container from its row.</summary>
public enum DockerContainerAction
{
    Start,
    Stop,
    Restart,
}
