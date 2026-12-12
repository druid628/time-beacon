namespace TimeWidget.Core.ScreenTime;

public sealed record ScreenTimeSnapshot(
    DateOnly Day,
    TimeSpan Today,
    TimeSpan CurrentSession,
    bool IsActive);
