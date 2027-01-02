using System.Text.Json;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Persistence.BotCommands;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.MusicSettings;

/// <summary>Applies the projection using the existing database clock and grant expiry checks.</summary>
public sealed class PremiumGrantRepository(IDbContextFactory<PlaybackCommandDbContext> contextFactory) : IPremiumGrantRepository
{
    /// <inheritdoc />
    public async Task ApplyAsync(PremiumGrantSnapshot snapshot, CancellationToken cancellationToken)
    {
        var grants = snapshot.Grants.Select(grant => new { guild = grant.GuildId, expires = grant.Expires });
        using var payload = JsonSerializer.SerializeToDocument(new
        {
            captured = snapshot.Captured,
            grants
        });
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.CurrentRole().Select(role => PlaybackCommandDbContext.ApplyGrants(payload) != null)
            .SingleAsync(cancellationToken);
    }
}
