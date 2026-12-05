using iConsole.Localization;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iTerminal.Application.Helper;
using iTerminal.Application.Services.Processes;
using System.Formats.Tar;
using System.IO.Pipelines;
using System.Globalization;
using System.Text.RegularExpressions;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Docker;

/// <summary>The <c>docker://</c> drive's back-end. See <see cref="DockerDriveService"/>.</summary>
public interface IDockerDriveService : IEntryListingFileSystem
{
    /// <summary>Lists the containers (drive root) or a folder inside one, without its <c>..</c> row.</summary>
    new Task<IReadOnlyList<IEntry>> ListAsync(Url url, CancellationToken cancellationToken);

    /// <summary>Starts, stops or restarts <paramref name="container"/>; throws with the CLI's error put into words.</summary>
    Task ControlAsync(string container, DockerContainerAction action, CancellationToken cancellationToken);

    /// <summary>The last <paramref name="lines"/> lines of the container's log, stdout and stderr in the order they were written.</summary>
    Task<IReadOnlyList<string>> GetLogsAsync(string container, int lines, CancellationToken cancellationToken);

    /// <summary>
    /// Runs <paramref name="command"/> with <c>sh -c</c> inside the container, in
    /// <paramref name="workingDirectory"/> (an absolute path inside it), with a closed stdin.
    /// </summary>
    Task<ProcessOutput> ExecAsync(string container, string workingDirectory, string command, CancellationToken cancellationToken);
}
