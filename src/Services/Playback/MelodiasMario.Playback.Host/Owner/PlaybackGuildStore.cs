using Microsoft.EntityFrameworkCore;

using MelodiasMario.Playback.Persistence.Database;

namespace MelodiasMario.Playback.Host.Owner;

public sealed class PlaybackGuildStore(IDbContextFactory<PlaybackDbContext> factory) : IPlaybackGuildInitializer
{
    public async Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.EnsureGuildExistsAsync(guildId, cancellationToken);
    }
}
