namespace iTerminal.Application.Formats.Har;

/// <summary>Turns one HAR entry into the lines of its details view: the request, the response, the timings and the bodies.</summary>
public interface IHarEntryDetailsBuilder
{
    IReadOnlyList<string> Build(HarEntry entry);
}
