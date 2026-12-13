namespace iTerminal.Presentation.Xaml.Services;

/// <summary>Whether a deleted item goes to the recycle bin (the default) or is removed at once.</summary>
public interface IDeletePolicy
{
    bool UseRecycleBin { get; }
}

/// <summary>The application's policy: deleted items go to the recycle bin.</summary>
public sealed class RecycleBinDeletePolicy : IDeletePolicy
{
    public bool UseRecycleBin => true;
}

/// <summary>Deleted items are removed at once. The end-to-end suite uses it, so no test touches the user's recycle bin.</summary>
public sealed class PermanentDeletePolicy : IDeletePolicy
{
    public bool UseRecycleBin => false;
}
