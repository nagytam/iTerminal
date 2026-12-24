using System.Globalization;
using System.Text.RegularExpressions;

namespace iTerminal.Application.Services.Search;

/// <summary>
/// The fields of Find Files under a name, as they are saved. The size and the age are kept as typed, so an age in days is counted
/// from the day the search runs.
/// </summary>
public sealed record SavedSearch(
    string Name,
    string Patterns = "",
    bool NameIsRegex = false,
    string Containing = "",
    bool ContainingIsRegex = false,
    string Folder = "",
    bool IncludeSubfolders = true,
    string LargerMegabytes = "",
    string OlderDays = "");

/// <summary>Turns the fields of Find Files into a query; the dialog and a saved search run from the menu check them alike.</summary>
public static class SearchCriteria
{
    public static bool TryBuild(SavedSearch fields, out FileSearchQuery? query, out string error)
    {
        query = null;
        string start = (fields.Folder ?? string.Empty).Trim();
        if (!Directory.Exists(start))
        {
            error = $"There is no folder {start}.";
            return false;
        }

        // Spaces around wildcard patterns are slips; in a regular expression they are part of it.
        string patterns = fields.NameIsRegex ? fields.Patterns ?? string.Empty : (fields.Patterns ?? string.Empty).Trim();
        string containing = fields.Containing ?? string.Empty;
        if ((fields.NameIsRegex && !IsRegex(patterns, out string problem)) || (fields.ContainingIsRegex && !IsRegex(containing, out problem)))
        {
            error = "The regular expression is not valid: " + problem;
            return false;
        }

        if (!TryParseOptional(fields.LargerMegabytes, out double? megabytes) || !TryParseOptional(fields.OlderDays, out double? days))
        {
            error = "Larger MB and Older days are numbers, or blank.";
            return false;
        }

        // A blank name means every name: the wildcard says so, and a regular expression stays blank, since "*" is not one.
        if (patterns.Length == 0 && !fields.NameIsRegex)
        {
            patterns = "*";
        }

        query = new FileSearchQuery(Path.GetFullPath(start), patterns, containing, fields.IncludeSubfolders,
            megabytes is { } size ? (long)(size * 1024 * 1024) : null,
            days is { } age ? DateTime.Now.AddDays(-age) : null,
            fields.ContainingIsRegex,
            fields.NameIsRegex);
        error = string.Empty;
        return true;
    }

    private static bool IsRegex(string text, out string problem)
    {
        problem = string.Empty;
        try
        {
            _ = new Regex(text, RegexOptions.None, TimeSpan.FromSeconds(1));
            return true;
        }
        catch (ArgumentException exception)
        {
            problem = exception.Message;
            return false;
        }
    }

    /// <summary>A blank is no limit; anything else must be a number that is not negative.</summary>
    private static bool TryParseOptional(string? text, out double? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) || number is not (>= 0 and <= 1_000_000_000))
        {
            return false;
        }

        value = number;
        return true;
    }
}
