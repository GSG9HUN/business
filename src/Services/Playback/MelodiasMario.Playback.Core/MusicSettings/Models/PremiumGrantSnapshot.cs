namespace MelodiasMario.Playback.Core.MusicSettings.Models;

/// <summary>Contains all active guild grants at one Identity database timestamp.</summary>
public sealed record PremiumGrantSnapshot(DateTimeOffset Captured, IReadOnlyList<(ulong GuildId, DateTimeOffset Expires)> Grants);
