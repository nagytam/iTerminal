using iConsole.Data;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Commands;
using System.ComponentModel;

namespace iTerminal.Presentation.Helper;

/// <summary>
/// Posts a notification when a copy, move, delete, compress or extract is over.
///
/// The progress window is the only other place the outcome is shown, and it is gone the moment the
/// task succeeds — or earlier, when the user closed it to get on with something else, which is the
/// case a notification is for: the operation finishes behind whatever they went on to do.
/// </summary>
public static class TaskNotificationHelper
{
    /// <summary>
    /// Notifies once, when <paramref name="task"/> finishes — or at once when it already has: a small
    /// local copy is regularly over before the caller gets as far as this, and the one status change
    /// a task raises would then have gone by unheard.
    /// </summary>
    public static void NotifyWhenFinished(BackgroundTask task, INotificationService? notificationService)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (notificationService is null)
        {
            return;
        }

        var notified = 0;

        void NotifyIfFinished()
        {
            // The status can change between the subscription and the check below, on a worker
            // thread: both paths come through here and only the first one posts.
            if (task.Status == iConsole.Data.TaskStatus.Started
                || Interlocked.Exchange(ref notified, 1) != 0)
            {
                return;
            }

            task.PropertyChanged -= OnTaskChanged;
            var (title, message, severity) = Describe(task);
            notificationService.Notify(title, message, severity);
        }

        void OnTaskChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(BackgroundTask.Status))
            {
                NotifyIfFinished();
            }
        }

        task.PropertyChanged += OnTaskChanged;
        NotifyIfFinished();
    }

    /// <summary>
    /// Turns a finished task into a title and a message. The tasks describe themselves for the
    /// progress window, in one of two shapes: a heading, what it was done to, and a last line saying
    /// how it ended ("Copy file / &lt;from&gt; / to / &lt;to&gt; / finished"), or a sentence that
    /// already says everything ("Compressed 3 file(s) into a.zip").
    /// </summary>
    internal static (string Title, string? Message, NotificationSeverity Severity) Describe(BackgroundTask task)
    {
        var lines = (task.Description ?? string.Empty)
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();
        var heading = lines.Count > 0 ? lines[0] : task.Name;
        var endsWithOutcome = lines.Count > 1 && IsOutcome(lines[^1]);
        List<string> details;
        if (endsWithOutcome) details = lines[1..^1];
        else if (lines.Count > 1) details = lines[1..];
        else details = [];
        string? detail = null;
        if (!string.IsNullOrWhiteSpace(task.Subject)) detail = task.Subject;
        else if (details.Count > 0) detail = string.Join(" ", details);

        if (task.Error is not null)
        {
            // "Compress failed: <the message>" — the message is the Error, shown once, underneath.
            var failedAt = heading.IndexOf(" failed:", StringComparison.OrdinalIgnoreCase);
            var title = heading;
            if (failedAt > 0) title = heading[..(failedAt + " failed".Length)];
            else if (endsWithOutcome) title = $"{heading} failed";
            return (title, task.Error, NotificationSeverity.Error);
        }

        if (task.Status == iConsole.Data.TaskStatus.Canceled)
        {
            return (endsWithOutcome ? $"{heading} cancelled" : heading, detail, NotificationSeverity.Warning);
        }

        return (endsWithOutcome ? $"{heading} finished" : heading, detail, NotificationSeverity.Success);
    }

    /// <summary>
    /// A transfer in a few words: the entry's name and the folder it goes to ("readme.txt to target"),
    /// with the new name too when the transfer renames it ("a.txt to target/b.txt"). Names rather than
    /// paths: two of those do not fit a toast, and the panels already show where the folders are.
    /// </summary>
    /// <summary>
    /// The text a failed task shows for <paramref name="exception"/>. A null reference says nothing about where it came
    /// from, and a failure seen once on a CI runner could not be traced for lack of a stack, so for that one the throwing
    /// method (and the line, where the build has symbols) is added; other exceptions say enough in their message.
    /// </summary>
    public static string FailureText(Exception exception)
    {
        if (exception is not NullReferenceException)
        {
            return exception.Message;
        }

        var frame = new System.Diagnostics.StackTrace(exception, true).GetFrame(0);
        var method = frame?.GetMethod();
        if (method is null)
        {
            return exception.Message;
        }

        var line = frame!.GetFileLineNumber();
        var file = frame.GetFileName();
        var where = $"{method.DeclaringType?.Name}.{method.Name}";
        return line > 0 && file is not null
            ? $"{exception.Message} ({where} in {Path.GetFileName(file)}:{line})"
            : $"{exception.Message} ({where})";
    }

    public static string TransferSubject(Url sourceUrl, Url targetUrl)
    {
        var name = FocusedEntry.NameOf(sourceUrl);
        var targetPath = (targetUrl?.FullUrl ?? string.Empty).TrimEnd('/', '\\');
        var cut = targetPath.LastIndexOfAny(['/', '\\']);
        if (cut < 0)
        {
            return name;
        }

        var targetName = targetPath[(cut + 1)..];
        var folder = targetPath[..cut].TrimEnd('/', '\\');
        var folderCut = folder.LastIndexOfAny(['/', '\\']);
        var folderName = folderCut >= 0 ? folder[(folderCut + 1)..] : folder;
        if (folderName.Length == 0)
        {
            folderName = folder.Length > 0 ? folder : targetPath[..(cut + 1)];
        }

        return string.Equals(targetName, name, StringComparison.OrdinalIgnoreCase)
            ? $"{name} to {folderName}"
            : $"{name} to {folderName}{targetPath[cut]}{targetName}";
    }

    private static bool IsOutcome(string line) =>
        line.StartsWith("finished", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("cancelled", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("started", StringComparison.OrdinalIgnoreCase);
}
