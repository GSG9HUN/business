using DC_bot.Db;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using Microsoft.EntityFrameworkCore;

namespace API.Handlers.Discovery;

/// <summary>Transitional Playback read adapter. A missing player never creates a guild or playback row.</summary>
public sealed class LegacyCurrentTrackReader(IDbContextFactory<BotDbContext> factory) : ICurrentTrackReader
{
    public async Task<TrackSeed?> CaptureAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var encoded = await db.GuildPlaybackStates.Where(state => state.GuildId == guildId)
            .Select(state => state.CurrentTrackIdentifier).SingleOrDefaultAsync(cancellationToken);
        if (encoded is null || DiscoveryTrackMapper.Parse(encoded) is not { } track)
        {
            return null;
        }

        return new TrackSeed(track.SourceName ?? string.Empty, track.Identifier, encoded, track.Title, track.Author, track.Uri?.ToString());
    }
}
