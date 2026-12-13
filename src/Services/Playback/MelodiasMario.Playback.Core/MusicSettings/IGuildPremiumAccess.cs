namespace MelodiasMario.Playback.Core.MusicSettings;

/// <summary>Identity owns the current entitlement and expiry decision.</summary>
public interface IGuildPremiumAccess
{
    Task<bool> IsPremiumAsync(ulong guildId, ulong userId, CancellationToken cancellationToken);
}
