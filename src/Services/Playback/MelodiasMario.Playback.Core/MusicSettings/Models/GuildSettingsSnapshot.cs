namespace MelodiasMario.Playback.Core.MusicSettings.Models;

public sealed record GuildSettingsSnapshot(GuildSettingsAccess Access, bool Persistent,
    bool Autoplay, GuildMusicControlSettingsRecord Controls);
