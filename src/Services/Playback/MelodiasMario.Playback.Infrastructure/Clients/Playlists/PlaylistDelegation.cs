namespace MelodiasMario.Playback.Infrastructure.Clients.Playlists;

/// <summary>Bind the authenticated origin to one asynchronous command, including singleton use cases.</summary>
public sealed class PlaylistDelegation : IDisposable
{
    private static readonly AsyncLocal<PlaylistDelegation?> Slot = new();
    private readonly PlaylistDelegation? _previous;
    private bool _disposed;

    private PlaylistDelegation(ulong userId, ulong guildId, bool mobile)
    {
        UserId = userId;
        GuildId = guildId;
        Mobile = mobile;
        _previous = Slot.Value;
        Slot.Value = this;
    }

    internal ulong UserId
    {
        get;
    }
    private ulong GuildId
    {
        get;
    }
    internal bool Mobile
    {
        get;
    }

    internal static PlaylistDelegation Current => Slot.Value is { _disposed: false, UserId: > 0 } current
        ? current : throw new InvalidOperationException("Missing authenticated playlist actor.");

    public static PlaylistDelegation Discord(ulong userId, ulong guildId) => new(userId, guildId, false);

    public static PlaylistDelegation MobileRequest(ulong userId, ulong guildId) => new(userId, guildId, true);

    internal void RequireGuild(ulong guildId)
    {
        if (guildId == 0 || GuildId != guildId)
        {
            throw new InvalidOperationException("Playlist delegation does not match the guild.");
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            Slot.Value = _previous;
        }
    }
}
