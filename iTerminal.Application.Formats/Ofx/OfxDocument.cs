namespace iTerminal.Application.Formats.Ofx;

/// <summary>A bank, credit-card or investment download: the institution, the OFX version and the statements in the file.</summary>
public sealed record OfxDocument(string Version, string? Institution, string? InstitutionId, IReadOnlyList<OfxStatement> Statements);

/// <summary>One statement: the account it covers, its period, its balances and its transactions.</summary>
public sealed record OfxStatement(
    string Kind,
    string Currency,
    string AccountId,
    string? BankId,
    string? AccountType,
    DateOnly? Start,
    DateOnly? End,
    decimal? LedgerBalance,
    DateOnly? LedgerBalanceDate,
    decimal? AvailableBalance,
    IReadOnlyList<OfxTransaction> Transactions);

/// <summary>One STMTTRN: a posting with its date, signed amount and the payee and memo the bank gave.</summary>
public sealed record OfxTransaction(DateOnly? Posted, string Type, decimal? Amount, string? Id, string? CheckNumber, string? Name, string? Memo);
