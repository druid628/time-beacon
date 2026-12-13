namespace TimeWidget.Core.TimeAwareness;

public sealed record TimeReflectionRecord(
    Guid Id,
    DateTimeOffset SubmittedAtUtc,
    long EstimatedSeconds,
    long ActualSessionSeconds,
    long TimerDurationSeconds,
    string? TransitionTask);
