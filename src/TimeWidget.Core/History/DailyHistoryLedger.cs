namespace TimeWidget.Core.History;

public sealed class DailyHistoryLedger
{
    private readonly List<DailyTotal> _entries;

    public DailyHistoryLedger(IEnumerable<DailyTotal>? entries = null)
    {
        _entries = entries?.ToList() ?? [];
    }

    public IReadOnlyList<DailyTotal> Entries => _entries;

    public void Archive(DateOnly day, TimeSpan total)
    {
        if (total <= TimeSpan.Zero)
        {
            return;
        }

        _entries.RemoveAll(item => item.Day == day);
        _entries.Add(new DailyTotal(day, Math.Max(0, (long)total.TotalSeconds)));
    }

    public void Prune(DateOnly today)
    {
        var oldest = today.AddDays(-31);
        _entries.RemoveAll(item => item.Day < oldest || item.Day >= today);
        _entries.Sort((left, right) => right.Day.CompareTo(left.Day));
        if (_entries.Count > 31)
        {
            _entries.RemoveRange(31, _entries.Count - 31);
        }
    }

    public void Clear() => _entries.Clear();
}
