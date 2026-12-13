using System.IO;

namespace TimeWidget.App.Persistence;

internal static class ProductDataPaths
{
    public static string CurrentDirectory { get; } = Initialize();

    private static string Initialize()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var current = Path.Combine(localAppData, "TimeBeacon");
        var legacy = Path.Combine(localAppData, "TimeWidget");

        if (!Directory.Exists(current) && Directory.Exists(legacy))
        {
            try
            {
                Directory.Move(legacy, current);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException)
            {
                // Continue with the new location if the legacy directory cannot be moved.
            }
        }

        return current;
    }
}
