using System.Text.Json;
using MelodiasMario.Application.Discovery.Models;

namespace MelodiasMario.Infrastructure.Lavalink.Discovery;

/// <summary>Maps provider JSON fields while leaving text-versus-lines fallback to Application.</summary>
internal static class DiscoveryLyricsMapper
{
    private const string TextProperty = "text";
    private const string LinesProperty = "lines";
    private const string LineProperty = "line";

    /// <summary>Reads valid provider text and line strings without exposing JSON ownership outside Infrastructure.</summary>
    public static LyricsDocument Map(JsonElement root)
    {
        var text = root.TryGetProperty(TextProperty, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;
        IReadOnlyList<string?>? result = null;

        if (string.IsNullOrWhiteSpace(text)
            && root.TryGetProperty(LinesProperty, out var lines)
            && lines.ValueKind == JsonValueKind.Array)
        {
            result = lines.EnumerateArray()
                .Where(line =>
                    line.TryGetProperty(LineProperty, out var content)
                        && content.ValueKind == JsonValueKind.String)
                .Select(line => line.GetProperty(LineProperty).GetString())
                .ToArray();
        }

        return new LyricsDocument(text, result);
    }
}
