using DC_bot.Constants;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Music.Discovery;
using DC_bot.Interface.Service.Music.Events;
using DC_bot.Interface.Service.Music.Lifecycle;
using DC_bot.Interface.Service.Music.Presentation;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Service.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace DC_bot.Service.Music.Playback;

/// <summary>Joins the requested voice channel and binds the captured Discord player to the Core generation.</summary>
internal sealed class DiscordPlaybackRequestContext(
    IDiscordChannel voiceChannel,
    IDiscordMessage message,
    IPlayerConnectionService connection,
    IPlaybackEventHandlerService events,
    ITrackNotificationService notifications,
    ISearchPickerHandler picker,
    IRecommendationService recommendations,
    GuildPlaybackSessions sessions,
    ITrackSerializer serializer,
    IPlaybackFeedback feedback) : IPlaybackRequestContext
{
    public IPlaybackFeedback Feedback => feedback;

    public async Task<PlaybackSession?> JoinAsync(CancellationToken cancellationToken)
    {
        var guildId = message.Channel.Guild.Id;
        var existing = sessions.CaptureCurrent(guildId);
        if (voiceChannel.Guild.Id != guildId || (existing is not null && existing.Player.VoiceChannelId != voiceChannel.Id))
        {
            await notifications.SendValidationAsync(message.Channel, LocalizationKeys.PlaybackWrongVoiceChannel, cancellationToken);
            return null;
        }

        recommendations.ManualRequest(guildId);
        var (player, _, joinedGuild, valid) = await connection.TryJoinAndValidateAsync(message, voiceChannel, cancellationToken);
        if (!valid || player is null)
        {
            return null;
        }

        if (joinedGuild != guildId || player.VoiceChannelId != voiceChannel.Id)
        {
            await notifications.SendValidationAsync(message.Channel, LocalizationKeys.PlaybackWrongVoiceChannel, cancellationToken);
            return null;
        }

        var session = sessions.Capture(guildId, player) ?? throw new PlaybackSessionExpiredException();
        events.RegisterPlaybackFinishedHandler(guildId, player, message.Channel);
        return sessions.ToCore(session);
    }

    public Task<int?> SelectAsync(PlaybackSession session, IReadOnlyList<string> tracks, PickerSelections.Selection selection,
        CancellationToken cancellationToken) =>
        picker.SelectAsync(message, sessions.ResolvePlayerSession(session) ?? throw new PlaybackSessionExpiredException(), tracks, selection, cancellationToken);

    public string? ReadUri(string encoded) => serializer.Deserialize(encoded).ToLavalinkTrack().Uri?.ToString();
}
