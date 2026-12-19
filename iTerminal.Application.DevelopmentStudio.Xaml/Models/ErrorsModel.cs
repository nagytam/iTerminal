using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>One error or warning, with the file it is in resolved against the project's folder.</summary>
public sealed record ErrorRow(BuildDiagnostic Diagnostic, string Path)
{
    public override string ToString() =>
        $"{(Diagnostic.IsError ? "error  " : "warning")}  {System.IO.Path.GetFileName(Path)}:{Diagnostic.Line}  {Diagnostic.Message}";
}

/// <summary>The errors and warnings of the last build, test run or code analysis, errors first.</summary>
public sealed class ErrorsModel : ObservableModel
{
    public const string Footer = "Enter open the file  Esc close";

    private ErrorRow? _current;

    public ErrorsModel(IReadOnlyList<ErrorRow> rows)
    {
        Rows = [.. rows.OrderByDescending(row => row.Diagnostic.IsError)];
        _current = Rows.Count > 0 ? Rows[0] : null;
        Status = $"{rows.Count(row => row.Diagnostic.IsError)} errors, {rows.Count(row => !row.Diagnostic.IsError)} warnings";
    }

    public IReadOnlyList<ErrorRow> Rows { get; }

    public ErrorRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get; }
}
