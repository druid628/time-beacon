using System.Text.Json.Serialization;

namespace TimeWidget.App.Persistence;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(PersistedAppState))]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class AppJsonContext : JsonSerializerContext
{
}
