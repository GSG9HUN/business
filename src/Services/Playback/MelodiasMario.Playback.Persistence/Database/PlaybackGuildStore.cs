using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Database;

public sealed class PlaybackGuildStore(IDbContextFactory<PlaybackDbContext> factory)
{
    public async Task EnsureAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.EnsureGuildExistsAsync(guildId, cancellationToken);
    }
}
