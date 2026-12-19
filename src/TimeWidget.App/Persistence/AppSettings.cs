namespace TimeWidget.App.Persistence;

internal sealed record AppSettings
{
    public int SchemaVersion { get; init; } = 1;

    public bool StartWithWindows { get; init; }

    public int IdleThresholdMinutes { get; init; } = 5;

    public string ShortcutKey { get; init; } = "T";

    public string Theme { get; init; } = "System";

    public bool Use24HourTime { get; init; }

    public bool CheckForUpdatesAutomatically { get; init; } = true;

    public DateTimeOffset? LastUpdateCheckUtc { get; init; }

    public double? WidgetLeft { get; init; }

    public double? WidgetTop { get; init; }
}
