namespace MelodiasMario.Playback.Infrastructure.Clients.Playlists;

internal static class PlaylistQuery
{
    internal static string Build(string? expectedName, string? commandId = null, string? name = null)
    {
        var values = new Dictionary<string, string?> { ["expectedName"] = expectedName, ["commandId"] = commandId, ["name"] = name };
        var parts = values.Where(pair => pair.Value is not null).Select(pair => pair.Key + "=" + Uri.EscapeDataString(pair.Value!));
        var query = string.Join("&", parts);
        return query.Length == 0 ? "" : "?" + query;
    }
}
