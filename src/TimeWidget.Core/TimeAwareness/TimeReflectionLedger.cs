namespace TimeWidget.Core.TimeAwareness;

public sealed class TimeReflectionLedger
{
    public const int RetentionDays = 365;

    private readonly List<TimeReflectionRecord> _entries;

    public TimeReflectionLedger(IEnumerable<TimeReflectionRecord>? entries = null)
    {
        _entries = entries?.ToList() ?? [];
    }

    public IReadOnlyList<TimeReflectionRecord> Entries => _entries;

    public bool Add(TimeReflectionRecord record)
    {
        if (_entries.Any(item => item.Id == record.Id))
        {
            return false;
        }

        _entries.Add(record);
        return true;
    }

    public void Prune(DateOnly today)
    {
        var oldest = today.AddDays(-RetentionDays);
        _entries.RemoveAll(item => DateOnly.FromDateTime(item.SubmittedAtUtc.ToLocalTime().DateTime) < oldest);
        _entries.Sort((left, right) => right.SubmittedAtUtc.CompareTo(left.SubmittedAtUtc));
    }

    public void Clear() => _entries.Clear();
}
