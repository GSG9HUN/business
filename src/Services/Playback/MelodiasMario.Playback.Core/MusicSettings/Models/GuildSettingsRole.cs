namespace MelodiasMario.Playback.Core.MusicSettings.Models;

/// <summary>A selectable Discord role; identifiers remain strings for mobile precision.</summary>
/// <param name="Id">Discord role identifier.</param>
/// <param name="Name">Current role display name.</param>
public sealed record GuildSettingsRole(string Id, string Name);
