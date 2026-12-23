namespace AmLichDesktop.Models;

public enum ReminderCalendarType
{
    Solar,
    Lunar
}

public enum ReminderRecurrence
{
    None,
    Monthly,
    Yearly
}

public sealed class ReminderItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public ReminderCalendarType CalendarType { get; set; } = ReminderCalendarType.Solar;
    public ReminderRecurrence Recurrence { get; set; } = ReminderRecurrence.None;

    // Date fields in either Solar or Lunar calendar depending on CalendarType
    public int Year { get; set; }
    public int Month { get; set; }
    public int Day { get; set; }
    public bool IsLeapMonth { get; set; }

    // Optional HH:mm time (e.g. "08:30")
    public string? RemindTime { get; set; }

    public bool IsCompleted { get; set; }
    public string? LastNotifiedDate { get; set; }

    // Cloud sync metadata (Google Drive AppData & Google Calendar)
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
    public string? GoogleCalendarEventId { get; set; }

    public string CalendarBadge => CalendarType == ReminderCalendarType.Lunar ? "Âm lịch" : "Dương lịch";

    public string RecurrenceBadge => Recurrence switch
    {
        ReminderRecurrence.Monthly => "Hằng tháng",
        ReminderRecurrence.Yearly => "Hằng năm",
        _ => "Một lần"
    };

    public string ScheduleDateSummary
    {
        get
        {
            if (CalendarType == ReminderCalendarType.Solar)
            {
                return Recurrence switch
                {
                    ReminderRecurrence.Monthly => $"Ngày {Day:00} hằng tháng (DL)",
                    ReminderRecurrence.Yearly => $"{Day:00}/{Month:00} hằng năm (DL)",
                    _ => $"{Day:00}/{Month:00}/{Year} (DL)"
                };
            }

            string monthLabel = IsLeapMonth ? $"{Month}N" : Month.ToString();
            return Recurrence switch
            {
                ReminderRecurrence.Monthly => $"Ngày {Day} hằng tháng (ÂL)",
                ReminderRecurrence.Yearly => $"{Day}/{monthLabel} hằng năm (ÂL)",
                _ => $"{Day}/{monthLabel}/{Year} (ÂL)"
            };
        }
    }

    public string MetaDisplay
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(RemindTime))
                parts.Add(RemindTime);
            parts.Add(CalendarBadge);
            if (Recurrence != ReminderRecurrence.None)
                parts.Add(RecurrenceBadge);
            return string.Join(" · ", parts);
        }
    }
}

public sealed class ReminderDisplayItem
{
    public ReminderItem Item { get; init; } = null!;
    public string Subtitle { get; init; } = string.Empty;
    public string? CountdownBadge { get; init; }

    public string Title => Item.Title;
    public bool IsCompleted => Item.IsCompleted;
    public bool IsLunar => Item.CalendarType == ReminderCalendarType.Lunar;
    public string? TimeBadge => string.IsNullOrWhiteSpace(Item.RemindTime) ? null : Item.RemindTime;
    public bool HasTimeBadge => !string.IsNullOrWhiteSpace(Item.RemindTime);
    public bool HasCountdownBadge => !string.IsNullOrWhiteSpace(CountdownBadge);

    public string CleanSubtitle
    {
        get
        {
            string s = Subtitle;
            if (!string.IsNullOrWhiteSpace(Item.RemindTime))
            {
                s = s.Replace($"⏰ {Item.RemindTime} · ", string.Empty)
                     .Replace($"{Item.RemindTime} · ", string.Empty)
                     .Replace($"⏰ {Item.RemindTime}", string.Empty)
                     .Trim();
            }
            return s;
        }
    }
}
