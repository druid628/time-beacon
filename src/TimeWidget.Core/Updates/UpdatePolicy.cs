namespace TimeWidget.Core.Updates;

public static class UpdatePolicy
{
    public static bool IsAutomaticCheckDue(
        bool enabled,
        DateTimeOffset? lastAttemptUtc,
        DateTimeOffset nowUtc)
    {
        if (!enabled)
        {
            return false;
        }

        return lastAttemptUtc is null ||
               nowUtc < lastAttemptUtc.Value ||
               nowUtc - lastAttemptUtc.Value >= TimeSpan.FromDays(1);
    }

    public static bool CanPresentUpdate(bool sessionAvailable, bool timerInactive) =>
        sessionAvailable && timerInactive;
}
