namespace iTerminal.Domain.Model;

/// <summary>A row whose size comes from its source rather than from its URL.</summary>
public interface ISizedEntry
{
    /// <summary>Size in bytes, when the source knows it; 0 otherwise.</summary>
    long Size { get; }
}
