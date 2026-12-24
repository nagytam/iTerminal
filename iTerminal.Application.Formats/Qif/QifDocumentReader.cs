namespace iTerminal.Application.Formats.Qif;

/// <summary>
/// Reads a Quicken Interchange Format file into its sections and records. Dates and amounts are kept as the file wrote
/// them, because QIF has no fixed date order or number format. A file with neither a header nor a record is refused with
/// <see cref="FormatException"/>.
/// </summary>
public static class QifDocumentReader
{
    public static QifDocument Read(string text)
    {
        List<QifSection> sections = [];
        List<QifRecord> records = [];
        List<QifField> fields = [];
        string? header = null;

        void EndRecord()
        {
            if (fields.Count > 0)
            {
                records.Add(new QifRecord([.. fields]));
                fields.Clear();
            }
        }

        void EndSection()
        {
            EndRecord();
            if (header is not null || records.Count > 0)
            {
                sections.Add(new QifSection(header ?? string.Empty, [.. records]));
            }
            records.Clear();
        }

        foreach (string raw in text.ReplaceLineEndings("\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line[0] == '!')
            {
                EndSection();
                header = line[1..].Trim();
            }
            else if (line == "^")
            {
                EndRecord();
            }
            else
            {
                fields.Add(new QifField(line[0], line[1..].Trim()));
            }
        }

        EndSection();
        if (sections.Count == 0)
        {
            throw new FormatException("the file has no QIF header or record");
        }

        return new QifDocument(sections);
    }
}
