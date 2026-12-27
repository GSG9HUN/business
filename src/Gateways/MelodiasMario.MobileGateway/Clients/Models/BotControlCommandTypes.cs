namespace MelodiasMario.MobileGateway.Clients.Models;

/// <summary>
/// Defines command types submitted to the playback service.
/// </summary>
public static class BotControlCommandTypes
{
    public const string GuildSettings = "guildSettings";
    public const string AudioEffects = "audioEffects";

    public const string Join = "join";
    public const string Leave = "leave";
    public const string Stop = "stop";

    public const string Play = "play";
    public const string Pause = "pause";
    public const string Resume = "resume";
    public const string Skip = "skip";
    public const string Previous = "previous";
    public const string Seek = "seek";
    public const string SetVolume = "setVolume";

    public const string Repeat = "repeat";
    public const string RepeatList = "repeatList";

    public const string Clear = "clear";
    public const string Remove = "remove";
    public const string Shuffle = "shuffle";
    public const string MoveToIndex = "moveToIndex";

    public const string ImportPlaylist = "savePlaylist";
    public const string LoadPlaylist = "loadPlaylist";
    public const string AddSong = "addSong";
}
