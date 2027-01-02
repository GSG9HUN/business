namespace MelodiasMario.Discovery.Persistence.Search;

/// <summary>Maps the user_music_settings columns used by this service.</summary>
internal sealed class UserMusicSettingsEntity
{
    /// <summary>User identifier stored in user_music_settings.</summary>
    public decimal UserId { get; set; }

    /// <summary>Search Picker Enabled stored in user_music_settings.</summary>
    public bool SearchPickerEnabled { get; set; }
}
