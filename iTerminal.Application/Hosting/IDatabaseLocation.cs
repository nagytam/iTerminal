namespace iTerminal.Application.Hosting;

/// <summary>Where the database is, and whether the app runs in memory because another instance holds it.</summary>
public interface IDatabaseLocation
{
    /// <summary>True when the database could not be opened from its folder and the app runs in memory.</summary>
    bool IsInMemory { get; }

    /// <summary>Asks the other running instance to stop, so this one can take the database. Returns a message, or null.</summary>
    string? StopOtherInstance();
}
