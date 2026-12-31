namespace iTerminal.Application.AI;

/// <summary>Checks on a model endpoint's address.</summary>
public static class AiEndpoint
{
    /// <summary>True for plain http to another machine, where a key and the conversation can be read on the way.</summary>
    public static bool IsUnencryptedRemote(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback;
}
