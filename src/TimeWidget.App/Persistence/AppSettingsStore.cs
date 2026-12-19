using System.IO;
using System.Text.Json;

namespace TimeWidget.App.Persistence;

internal sealed class AppSettingsStore
{
    private readonly string _directory;
    private readonly string _settingsPath;

    public AppSettingsStore()
    {
        _directory = ProductDataPaths.CurrentDirectory;
        _settingsPath = Path.Combine(_directory, "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            using var stream = File.OpenRead(_settingsPath);
            var settings = JsonSerializer.Deserialize(stream, AppJsonContext.Default.AppSettings);
            return settings is { SchemaVersion: 1 } ? Validate(settings) : new AppSettings();
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(_directory);
        var temporaryPath = Path.Combine(_directory, $"settings.{Environment.ProcessId}.tmp");
        using (var stream = new FileStream(
                   temporaryPath,
                   FileMode.Create,
                   FileAccess.Write,
                   FileShare.None,
                   bufferSize: 4096,
                   FileOptions.WriteThrough))
        {
            JsonSerializer.Serialize(stream, Validate(settings), AppJsonContext.Default.AppSettings);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporaryPath, _settingsPath, overwrite: true);
    }

    private static AppSettings Validate(AppSettings settings) => settings with
    {
        IdleThresholdMinutes = Math.Clamp(settings.IdleThresholdMinutes, 1, 30),
        ShortcutKey = settings.ShortcutKey is "T" or "Y" or "W" ? settings.ShortcutKey : "T",
        Theme = settings.Theme is "System" or "Light" or "Dark" ? settings.Theme : "System",
        LastUpdateCheckUtc = IsReasonableTimestamp(settings.LastUpdateCheckUtc)
            ? settings.LastUpdateCheckUtc
            : null,
        WidgetLeft = IsCoordinate(settings.WidgetLeft) ? settings.WidgetLeft : null,
        WidgetTop = IsCoordinate(settings.WidgetTop) ? settings.WidgetTop : null
    };

    private static bool IsCoordinate(double? value) =>
        value is null || (double.IsFinite(value.Value) && Math.Abs(value.Value) < 100_000);

    private static bool IsReasonableTimestamp(DateTimeOffset? value) =>
        value is null || value.Value <= DateTimeOffset.UtcNow + TimeSpan.FromDays(1);
}
