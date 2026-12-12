using iTerminal.Application.Formats.Har;

namespace iTerminal.Application.Formats.Har;

/// <summary>The lines of a HAR entry's details view, behind <see cref="IHarEntryDetailsBuilder"/>.</summary>
public sealed class HarEntryDetailsBuilder : IHarEntryDetailsBuilder
{
    public IReadOnlyList<string> Build(HarEntry entry) => HarEntryDetails.Build(entry);
}
