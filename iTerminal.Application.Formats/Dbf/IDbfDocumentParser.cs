namespace iTerminal.Application.Formats.Dbf;

/// <summary>
/// Reads a dBase table. The implementation is in <c>iTerminal.Application.Formats</c>, so the dBase viewer here never references the binary reading.
/// </summary>
public interface IDbfDocumentParser
{
    /// <summary>
    /// Reads a table from its bytes. Throws <see cref="FormatException"/> when the bytes are not a dBase table.
    /// Blocking CPU work: call it from a worker thread.
    /// </summary>
    DbfDocument Parse(byte[] bytes);
}
