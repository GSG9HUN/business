using MelodiasMario.Playback.Core.Lifecycle;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>Ensures the Discord guild has a row in Playback storage.</summary>
public sealed class PlaybackGuildStore(IDbContextFactory<PlaybackDbContext> factory) : IPlaybackGuildInitializer
{
    /// <inheritdoc />
    public async Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.EnsureGuildExistsAsync(guildId, cancellationToken);
    }
}
