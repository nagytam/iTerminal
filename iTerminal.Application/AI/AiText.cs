namespace iTerminal.Application.AI;

/// <summary>Text that came from a server or a file, before it is drawn.</summary>
public static class AiText
{
    /// <summary>Without control characters, which the terminal would act on.</summary>
    public static string Printable(string text) => new([.. text.Select(c => char.IsControl(c) ? ' ' : c)]);
}
