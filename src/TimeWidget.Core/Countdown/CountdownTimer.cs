namespace TimeWidget.Core.Countdown;

/// <summary>
/// A single monotonic countdown. Session-ending events clear both running and expired state.
/// </summary>
public sealed class CountdownTimer
{
    private static readonly TimeSpan MinimumDuration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromMinutes(180);

    private CountdownSnapshot _snapshot = CountdownSnapshot.Empty;

    public event EventHandler? Expired;

    public CountdownSnapshot Snapshot => _snapshot;

    public void Start(TimeSpan duration)
    {
        if (duration < MinimumDuration || duration > MaximumDuration)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duration),
                "Timer duration must be between 1 and 180 minutes.");
        }

        _snapshot = new CountdownSnapshot(CountdownStatus.Running, duration, duration);
    }

    public void Advance(TimeSpan monotonicElapsed)
    {
        if (monotonicElapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(monotonicElapsed));
        }

        if (_snapshot.Status != CountdownStatus.Running)
        {
            return;
        }

        var remaining = _snapshot.Remaining - monotonicElapsed;
        if (remaining > TimeSpan.Zero)
        {
            _snapshot = _snapshot with { Remaining = remaining };
            return;
        }

        _snapshot = _snapshot with
        {
            Status = CountdownStatus.Expired,
            Remaining = TimeSpan.Zero
        };
        Expired?.Invoke(this, EventArgs.Empty);
    }

    public void Cancel() => _snapshot = CountdownSnapshot.Empty;

    public void EndSession() => _snapshot = CountdownSnapshot.Empty;

    public void Recover(TimeSpan originalDuration, DateTimeOffset deadlineUtc, DateTimeOffset nowUtc)
    {
        if (originalDuration < MinimumDuration || originalDuration > MaximumDuration)
        {
            Cancel();
            return;
        }

        var remaining = deadlineUtc - nowUtc;
        _snapshot = remaining > TimeSpan.Zero
            ? new CountdownSnapshot(CountdownStatus.Running, originalDuration, remaining)
            : new CountdownSnapshot(CountdownStatus.Expired, originalDuration, TimeSpan.Zero);
    }
}
