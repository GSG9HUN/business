namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>Accepts a guild name lookup or a target already authorized by the caller.</summary>
public abstract record PlaylistReference<T>
{
    private PlaylistReference()
    {
    }

    public sealed record ByName(ulong GuildId, string? Name) : PlaylistReference<T>;

    public sealed record Resolved(T Value) : PlaylistReference<T>;
}
