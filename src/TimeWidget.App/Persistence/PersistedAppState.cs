using TimeWidget.Core.Power;
using TimeWidget.Core.History;
using TimeWidget.Core.TimeAwareness;

namespace TimeWidget.App.Persistence;

internal sealed record PersistedAppState
{
    public int SchemaVersion { get; init; } = 2;

    public DateOnly Day { get; init; }

    public long TodaySeconds { get; init; }

    public long CurrentSessionSeconds { get; init; }

    public int? ActiveWindowsSessionId { get; init; }

    public UnplugRecord? LastUnplug { get; init; }

    public long? TimerOriginalSeconds { get; init; }

    public DateTimeOffset? TimerDeadlineUtc { get; init; }

    public int? TimerWindowsSessionId { get; init; }

    public string? TimerTransitionTask { get; init; }

    public long? CapturedActualSessionSeconds { get; init; }

    public long? SubmittedEstimateSeconds { get; init; }

    public Guid? SubmittedReflectionId { get; init; }

    public IReadOnlyList<DailyTotal> History { get; init; } = [];

    public IReadOnlyList<TimeReflectionRecord> TimeReflections { get; init; } = [];
}
