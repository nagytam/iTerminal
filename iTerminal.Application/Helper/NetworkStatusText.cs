using iConsole.Localization;
using System.Net.NetworkInformation;

namespace iTerminal.Application.Helper;

/// <summary>
/// An interface's operational status as a word in the chosen language. The network lists printed the enum's own name ("Up", "LowerLayerDown")
/// in a column of otherwise translated words, and the Status column's filter and sort matched that English name only.
/// </summary>
public static class NetworkStatusText
{
    /// <summary>The word for <paramref name="status"/>. In English it is the name the enum has always printed.</summary>
    public static string Of(OperationalStatus status) => status switch
    {
        OperationalStatus.Up => UiText.Get("NetStatus.Up", "Up"),
        OperationalStatus.Down => UiText.Get("NetStatus.Down", "Down"),
        OperationalStatus.Testing => UiText.Get("NetStatus.Testing", "Testing"),
        OperationalStatus.Unknown => UiText.Get("NetStatus.Unknown", "Unknown"),
        OperationalStatus.Dormant => UiText.Get("NetStatus.Dormant", "Dormant"),
        OperationalStatus.NotPresent => UiText.Get("NetStatus.NotPresent", "NotPresent"),
        OperationalStatus.LowerLayerDown => UiText.Get("NetStatus.LowerLayerDown", "LowerLayerDown"),
        _ => status.ToString(),
    };
}
