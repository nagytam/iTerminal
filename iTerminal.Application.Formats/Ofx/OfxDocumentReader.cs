using System.Globalization;
using System.Text.RegularExpressions;

namespace iTerminal.Application.Formats.Ofx;

/// <summary>
/// Reads an OFX 1.x (SGML) or 2.x (XML) download, which is also what a QFX file is, into its statements. A file with no
/// &lt;OFX&gt; element is refused with <see cref="FormatException"/>. Amounts are kept signed as the bank wrote them, and dates
/// are read from their leading yyyyMMdd; the time and the zone are not kept.
/// </summary>
public static partial class OfxDocumentReader
{
    private static readonly string[] StatementTags = ["STMTRS", "CCSTMTRS", "INVSTMTRS"];

    public static OfxDocument Read(string text)
    {
        int start = text.IndexOf("<OFX", StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            throw new FormatException("the file has no OFX element");
        }

        OfxElement root = OfxElement.Build(OfxTokenizer.Tokenize(text, start));
        OfxElement ofx = root.Child("OFX") ?? root;
        OfxElement? institution = ofx.Descendants("FI").FirstOrDefault();

        return new OfxDocument(
            Version(text[..start]),
            institution?.Text("ORG"),
            institution?.Text("FID"),
            [.. ofx.Descendants(StatementTags).Select(Statement)]);
    }

    private static OfxStatement Statement(OfxElement statement)
    {
        string kind = statement.Name switch
        {
            "CCSTMTRS" => "Credit card",
            "INVSTMTRS" => "Investment",
            _ => "Bank",
        };
        OfxElement? account = statement.Child("BANKACCTFROM") ?? statement.Child("CCACCTFROM") ?? statement.Child("INVACCTFROM");
        OfxElement? transactions = statement.Child("BANKTRANLIST") ?? statement.Child("INVTRANLIST");
        OfxElement? ledger = statement.Child("LEDGERBAL") ?? statement.Child("INVBAL");
        OfxElement? available = statement.Child("AVAILBAL");

        return new OfxStatement(
            kind,
            statement.Text("CURDEF") ?? string.Empty,
            account?.Text("ACCTID") ?? string.Empty,
            account?.Text("BANKID") ?? account?.Text("BROKERID"),
            account?.Text("ACCTTYPE"),
            Date(transactions?.Text("DTSTART")),
            Date(transactions?.Text("DTEND") ?? statement.Text("DTASOF")),
            Amount(ledger?.Text("BALAMT")),
            Date(ledger?.Text("DTASOF") ?? statement.Text("DTASOF")),
            Amount(available?.Text("BALAMT")),
            [.. statement.Descendants("STMTTRN").Select(Transaction)]);
    }

    private static OfxTransaction Transaction(OfxElement transaction) => new(
        Date(transaction.Text("DTPOSTED")),
        transaction.Text("TRNTYPE") ?? string.Empty,
        Amount(transaction.Text("TRNAMT")),
        transaction.Text("FITID"),
        transaction.Text("CHECKNUM"),
        transaction.Text("NAME"),
        transaction.Text("MEMO"));

    /// <summary>The version from the header: OFXHEADER and VERSION lines in OFX 1.x, the &lt;?OFX ...?&gt; instruction in 2.x.</summary>
    private static string Version(string header)
    {
        Match match = VersionPattern().Match(header);
        return match.Success ? match.Groups[1].Value : "unknown";
    }

    private static DateOnly? Date(string? text)
    {
        if (text is null || text.Length < 8)
        {
            return null;
        }

        return DateOnly.TryParseExact(text[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) ? date : null;
    }

    private static decimal? Amount(string? text) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal amount) ? amount : null;

    // Case-sensitive on purpose: the XML declaration's version="1.0" comes before the OFX instruction and must not match.
    [GeneratedRegex(@"VERSION[:=]""?(\d+)")]
    private static partial Regex VersionPattern();
}
