using TimeWidget.Core.Updates;

namespace TimeWidget.App.Updates;

internal sealed record UpdateRelease(
    ReleaseVersion Version,
    Uri ReleasePage,
    Uri InstallerDownload,
    string InstallerFileName,
    long InstallerSize,
    string Sha256Digest);

internal enum UpdateCheckStatus
{
    UpToDate,
    UpdateAvailable
}

internal sealed record UpdateCheckResult(UpdateCheckStatus Status, UpdateRelease? Release)
{
    public static UpdateCheckResult UpToDate { get; } = new(UpdateCheckStatus.UpToDate, null);

    public static UpdateCheckResult Available(UpdateRelease release) =>
        new(UpdateCheckStatus.UpdateAvailable, release);
}
