namespace TimeWidget.Core.ScreenTime;

/// <summary>
/// Accounts for active screen time without depending on a wall clock for durations.
/// The caller supplies monotonic elapsed time between observations.
/// </summary>
public sealed class ScreenTimeEngine
{
    private TimeSpan _idleThreshold;
    private DateOnly _day;
    private TimeSpan _today;
    private TimeSpan _session;
    private bool _wasActive;

    public ScreenTimeEngine(
        DateOnly initialDay,
        TimeSpan idleThreshold,
        TimeSpan initialToday = default,
        TimeSpan initialSession = default)
    {
        if (idleThreshold < TimeSpan.FromMinutes(1) || idleThreshold > TimeSpan.FromMinutes(30))
        {
            throw new ArgumentOutOfRangeException(
                nameof(idleThreshold),
                "The idle threshold must be between 1 and 30 minutes.");
        }

        if (initialToday < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(initialToday));
        }

        if (initialSession < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(initialSession));
        }

        _day = initialDay;
        _idleThreshold = idleThreshold;
        _today = initialToday;
        _session = initialSession;
    }

    public ScreenTimeSnapshot Observe(
        DateOnly localDay,
        TimeSpan monotonicElapsed,
        TimeSpan idleDuration,
        bool sessionAvailable)
    {
        if (monotonicElapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(monotonicElapsed));
        }

        if (idleDuration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(idleDuration));
        }

        if (localDay != _day)
        {
            _day = localDay;
            _today = TimeSpan.Zero;
        }

        var isActive = sessionAvailable && idleDuration < _idleThreshold;

        if (isActive)
        {
            if (_wasActive)
            {
                _today += monotonicElapsed;
                _session += monotonicElapsed;
            }
        }
        else if (_wasActive)
        {
            if (sessionAvailable && idleDuration >= _idleThreshold)
            {
                // The threshold is a grace period used to decide that the user is idle,
                // not active time. Remove the portion provisionally counted while waiting.
                var rollback = TimeSpan.FromTicks(
                    Math.Min(_today.Ticks, Math.Min(_idleThreshold.Ticks, _session.Ticks)));
                _today -= rollback;
                _session = TimeSpan.Zero;
            }
            else
            {
                _session = TimeSpan.Zero;
            }
        }

        _wasActive = isActive;
        return Snapshot();
    }

    public ScreenTimeSnapshot Snapshot() => new(_day, _today, _session, _wasActive);

    public void ChangeIdleThreshold(TimeSpan idleThreshold)
    {
        if (idleThreshold < TimeSpan.FromMinutes(1) || idleThreshold > TimeSpan.FromMinutes(30))
        {
            throw new ArgumentOutOfRangeException(
                nameof(idleThreshold),
                "The idle threshold must be between 1 and 30 minutes.");
        }

        _idleThreshold = idleThreshold;
    }

    public void ClearRecordedTime()
    {
        _today = TimeSpan.Zero;
        _session = TimeSpan.Zero;
        _wasActive = false;
    }
}
