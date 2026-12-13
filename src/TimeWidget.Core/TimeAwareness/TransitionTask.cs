using System.Text;

namespace TimeWidget.Core.TimeAwareness;

public static class TransitionTask
{
    public const int MaximumLength = 100;

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            builder.Append(char.IsControl(character) ? ' ' : character);
        }

        var normalized = string.Join(
            ' ',
            builder.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (normalized.Length == 0)
        {
            return null;
        }

        return normalized.Length <= MaximumLength
            ? normalized
            : normalized[..MaximumLength].TrimEnd();
    }
}
