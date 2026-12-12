using TimeWidget.Core.Power;
using TimeWidget.Core.History;

namespace TimeWidget.App.Persistence;

internal sealed record PersistedAppState
{
    public int SchemaVersion { get; init; } = 1;

    public DateOnly Day { get; init; }

    public long TodaySeconds { get; init; }

    public UnplugRecord? LastUnplug { get; init; }

    public long? TimerOriginalSeconds { get; init; }

    public DateTimeOffset? TimerDeadlineUtc { get; init; }

    public int? TimerWindowsSessionId { get; init; }

    public IReadOnlyList<DailyTotal> History { get; init; } = [];
}
