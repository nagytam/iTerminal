namespace iTerminal.Application.Services.Development;

/// <summary>
/// The breakpoints the Development studio keeps across start-ups, by file path and line (1-based). The use case holds them in
/// memory and calls this seam to read them once and to write each change; the implementation owns the storage and handles its
/// own failures, so a caller sees no storage exception.
/// </summary>
public interface IBreakpointRepository
{
    /// <summary>Reads every saved breakpoint. Returns an empty list when the storage cannot be read.</summary>
    Task<IReadOnlyList<(string Path, int Line)>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the breakpoint at the line when <paramref name="set"/> is true, and removes it when it is false.</summary>
    Task SaveAsync(string path, int line, bool set, CancellationToken cancellationToken = default);

    /// <summary>Removes every saved breakpoint.</summary>
    Task DeleteAllAsync(CancellationToken cancellationToken = default);
}
