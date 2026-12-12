using System.IO;
using System.Text.Json;

namespace TimeWidget.App.Persistence;

internal sealed class AppStateStore
{
    private readonly string _directory;
    private readonly string _statePath;
    private readonly string _backupPath;

    public AppStateStore()
    {
        _directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TimeWidget");
        _statePath = Path.Combine(_directory, "state.json");
        _backupPath = Path.Combine(_directory, "state.backup.json");
    }

    public PersistedAppState Load()
    {
        var state = TryLoad(_statePath) ?? TryLoad(_backupPath);
        return state is { SchemaVersion: 1 } ? state : new PersistedAppState();
    }

    public void Save(PersistedAppState state)
    {
        Directory.CreateDirectory(_directory);
        var temporaryPath = Path.Combine(_directory, $"state.{Environment.ProcessId}.tmp");

        using (var stream = new FileStream(
                   temporaryPath,
                   FileMode.Create,
                   FileAccess.Write,
                   FileShare.None,
                   bufferSize: 4096,
                   FileOptions.WriteThrough))
        {
            JsonSerializer.Serialize(stream, state, AppJsonContext.Default.PersistedAppState);
            stream.Flush(flushToDisk: true);
        }

        if (File.Exists(_statePath))
        {
            File.Copy(_statePath, _backupPath, overwrite: true);
        }

        File.Move(temporaryPath, _statePath, overwrite: true);
    }

    private static PersistedAppState? TryLoad(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize(stream, AppJsonContext.Default.PersistedAppState);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
