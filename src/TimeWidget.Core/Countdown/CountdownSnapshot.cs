namespace TimeWidget.Core.Countdown;

public sealed record CountdownSnapshot(
    CountdownStatus Status,
    TimeSpan OriginalDuration,
    TimeSpan Remaining)
{
    public static CountdownSnapshot Empty { get; } =
        new(CountdownStatus.None, TimeSpan.Zero, TimeSpan.Zero);
}
