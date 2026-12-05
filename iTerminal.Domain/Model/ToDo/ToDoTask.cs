using System.Globalization;
using System.Text.Json;

namespace iTerminal.Domain.Model.ToDo;

public enum ToDoPriority
{
    Normal,
    High,
    Low,
}

/// <summary>
/// One task: a subject, an optional due date, a priority, whether it is done and, optionally, the moment to be
/// reminded of it. Immutable, so a change is a <c>with</c> copy written back by <see cref="ToDoStore.Update"/>.
/// <see cref="RemindAt"/> is local time, and it is cleared once the reminder has been given (or the task is done).
/// </summary>
public sealed record ToDoTask(Guid Id, string Subject, DateOnly? DueDate, ToDoPriority Priority, bool IsComplete, DateTime? RemindAt = null)
{
    /// <summary>The form a reminder is typed in and read back in, so the edit line round-trips it.</summary>
    public const string ReminderFormat = "yyyy-MM-dd'T'HH:mm";

    /// <summary>Priority cycles Normal → High → Low → Normal, as the list's P key steps through it.</summary>
    public static ToDoPriority NextPriority(ToDoPriority priority) => priority switch
    {
        ToDoPriority.Normal => ToDoPriority.High,
        ToDoPriority.High => ToDoPriority.Low,
        _ => ToDoPriority.Normal,
    };

    /// <summary>
    /// Reads what the person typed: a leading <c>!</c> makes it high priority, a trailing <c>@yyyy-MM-dd</c> gives it a
    /// due date and a trailing <c>~time</c> sets a reminder (see <see cref="TryParseReminder"/>). The two trailing
    /// words may come in either order. <c>!Renew passport @2026-11-01 ~09:00</c> is a high-priority task due on
    /// 1 November 2026 that reminds at nine in the morning.
    /// </summary>
    public static bool TryParse(string text, Guid id, DateTime now, out ToDoTask? task, out string error)
    {
        task = null;
        var body = text.Trim();
        var priority = ToDoPriority.Normal;
        if (body.StartsWith('!'))
        {
            priority = ToDoPriority.High;
            body = body[1..].TrimStart();
        }

        var words = body.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        DateOnly? due = null;
        DateTime? remindAt = null;
        var sawReminder = false;
        while (words.Count > 0 && (words[^1].StartsWith('@') || words[^1].StartsWith('~')))
        {
            var word = words[^1];
            if (word.StartsWith('@'))
            {
                if (due is not null || !DateOnly.TryParseExact(word[1..], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    error = due is not null
                        ? "A task has one due date"
                        : $"\"{word}\" is not a due date; use @yyyy-MM-dd, e.g. @2026-11-01";
                    return false;
                }

                due = date;
            }
            else
            {
                if (sawReminder)
                {
                    error = "A task has one reminder";
                    return false;
                }

                if (!TryParseReminder(word[1..], now, out var reminder, out error) || reminder is null)
                {
                    // A bare "~" parses as "clear", which is not a reminder: say so rather than report an empty message.
                    if (error.Length == 0)
                    {
                        error = $"\"{word}\" is not a reminder time; use ~HH:mm or ~yyyy-MM-ddTHH:mm";
                    }

                    return false;
                }

                remindAt = reminder;
                sawReminder = true;
            }

            words.RemoveAt(words.Count - 1);
        }

        var subject = string.Join(' ', words);
        if (subject.Length == 0)
        {
            error = "A task needs a subject";
            return false;
        }

        task = new ToDoTask(id, subject, due, priority, IsComplete: false, remindAt);
        error = string.Empty;
        return true;
    }

    /// <summary>
    /// Reads a reminder time. <c>HH:mm</c> is the next time that clock reading comes round: today when it is still ahead,
    /// tomorrow when it has passed. <c>yyyy-MM-ddTHH:mm</c> is that exact moment and must still be ahead. Empty clears
    /// the reminder, and is accepted so that the reminder prompt can take one away. Times are local.
    /// </summary>
    public static bool TryParseReminder(string text, DateTime now, out DateTime? remindAt, out string error)
    {
        remindAt = null;
        var body = text.Trim();
        if (body.Length == 0)
        {
            error = string.Empty;
            return true;
        }

        if (TimeOnly.TryParseExact(body, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            var at = now.Date + time.ToTimeSpan();
            remindAt = at > now ? at : at.AddDays(1);
            error = string.Empty;
            return true;
        }

        if (DateTime.TryParseExact(body, ReminderFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
        {
            if (exact <= now)
            {
                error = "That reminder time has already passed";
                return false;
            }

            remindAt = exact;
            error = string.Empty;
            return true;
        }

        error = $"\"{body}\" is not a reminder time; use HH:mm or yyyy-MM-ddTHH:mm, e.g. 15:30 or 2026-11-01T09:00";
        return false;
    }
}


