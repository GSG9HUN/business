using System.Collections.Concurrent;
using System.Globalization;
using DC_bot.Constants;
using DC_bot.Helper;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Discovery;
using DC_bot.Interface.Service.Music.Playback.Models;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Service.Music.Lifecycle.Models;
using DC_bot.Service.Music.Lifecycle.Sessions;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using Lavalink4NET.Rest.Entities.Tracks;
using Lavalink4NET.Tracks;
using MelodiasMario.Playback.Core.Discovery;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.Discovery;

/// <summary>Owns expiring, single-use Discord search menus scoped to user, guild, message and player generation.</summary>
/// <param name="searchPickerClient">Persists personal opt-in preferences.</param>
/// <param name="sessions">Validates playback ownership after a delayed selection.</param>
/// <param name="localization">Formats all menu text through existing catalogs.</param>
/// <param name="logger">Records failed Discord presentation or interaction acknowledgement.</param>
/// <param name="responseBuilder">Creates localized embeds through the shared presentation boundary.</param>
public sealed class SearchPickerHandler(
    ISearchPickerClient searchPickerClient,
    GuildPlaybackSessions sessions,
    ILocalizationService localization,
    ILogger<SearchPickerHandler> logger,
    IResponseBuilder responseBuilder) : ISearchPickerHandler
{
    private const string Prefix = "music-search:";
    private readonly ConcurrentDictionary<string, PendingChoice> _pending = new();
    private readonly PickerSelections _selections = new();

    /// <summary>Retains one bounded live menu and its completion, without persistent SDK objects.</summary>
    private sealed class PendingChoice
    {
        public required ulong UserId;
        public required PlaybackSession Session;
        public required LavalinkTrack[] Tracks;
        public required DateTimeOffset Expires;
        public required PickerSelections.Selection Selection;
        public DiscordMessage? Message;
    }

    /// <inheritdoc />
    public void CancelPending(ulong guildId, ulong userId)
    {
        _selections.Cancel(guildId, userId);
    }

    private static bool IsUnavailable(Exception exception, CancellationToken token) =>
        !token.IsCancellationRequested && exception is HttpRequestException or OperationCanceledException
            or System.Text.Json.JsonException or InvalidDataException;

    /// <inheritdoc />
    public async Task<PlaybackControlResult> ConfigureAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken token = default)
    {
        var value = arguments.Trim().ToLowerInvariant();

        if (value is not ("" or "status" or "on" or "off"))
        {
            return PlaybackControlResult.Failed(localization.Get(message.Channel.Guild.Id, LocalizationKeys.DiscoveryInvalid),
                LocalizationKeys.DiscoveryInvalid);
        }

        bool enabled;
        try
        {
            bool? change = value is "on" or "off" ? value == "on" : null;
            enabled = await searchPickerClient.ConfigurePickerAsync(message.Author.Id, change, token);
        }
        catch (Exception exception) when (IsUnavailable(exception, token))
        {
            logger.LogWarning(exception, "Cannot access the search picker preference.");
            return PlaybackControlResult.Failed(localization.Get(message.Channel.Guild.Id, LocalizationKeys.SearchPickerClosed),
                LocalizationKeys.SearchPickerClosed);
        }

        return PlaybackControlResult.Succeeded(localization.Get(message.Channel.Guild.Id,
            enabled ? LocalizationKeys.SearchPickerEnabled : LocalizationKeys.SearchPickerDisabled)) with
        {
            IsInformational = value is "" or "status",
            ResponseTitleKey = value is "" or "status" ? null
                : enabled ? LocalizationKeys.ResponseOutcomeSearchPickerEnabledTitle
                : LocalizationKeys.ResponseOutcomeSearchPickerDisabledTitle
        };
    }

    /// <inheritdoc />
    public async Task<LavalinkTrack?> SelectAsync(
        IDiscordMessage message,
        PlaybackSession session,
        TrackLoadResult loaded,
        CancellationToken token = default)
    {
        var guildId = session.GuildId;
        var userId = message.Author.Id;
        token.ThrowIfCancellationRequested();

        if (!sessions.IsCurrent(session))
        {
            return null;
        }

        // Register before the remote read so an older slow request cannot replace a newer menu.
        using var selection = _selections.Begin(guildId, userId);
        bool enabled;
        try
        {
            enabled = await searchPickerClient.ConfigurePickerAsync(userId, null, token);
        }
        catch (Exception exception) when (IsUnavailable(exception, token))
        {
            logger.LogWarning(exception, "Search picker preference unavailable. Guild={GuildId}", guildId);
            return null;
        }

        token.ThrowIfCancellationRequested();

        if (!selection.IsCurrent || !sessions.IsCurrent(session))
        {
            return null;
        }

        if (!enabled)
        {
            return loaded.Track;
        }

        var tracks = loaded.Tracks.Take(5).ToArray();

        if (tracks.Length == 0)
        {
            return null;
        }

        var nonce = Guid.NewGuid().ToString("N");
        var pending = new PendingChoice
        {
            UserId = userId, Session = session, Tracks = tracks, Selection = selection,
            Expires = DateTimeOffset.UtcNow.AddSeconds(45)
        };
        _pending[nonce] = pending;
        var selected = false;
        try
        {
            var options = CreateOptions(tracks);
            var menu = new DiscordSelectComponent(Prefix + nonce,
                localization.Get(guildId, LocalizationKeys.SearchPickerPlaceholder), options);
            var rows = string.Join("\n", tracks.Select((track, index) =>
                $"**{index + 1}.** {DC_bot.Helper.DiscordTextSanitizer.EscapeMentions(track.Title)}"));
            var prompt = localization.Get(guildId, LocalizationKeys.SearchPickerDesignBody, rows);
            var channel = message.Channel.ToDiscordChannel();
            token.ThrowIfCancellationRequested();

            try
            {
                pending.Message = await channel.SendMessageAsync(new DiscordMessageBuilder()
                    .AddEmbed(responseBuilder.CreateEmbed(guildId, prompt, titleKey: LocalizationKeys.SearchPickerDesignTitle))
                    .AddActionRowComponent(menu));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                token.ThrowIfCancellationRequested();
                logger.LogDebug(exception, "Picker embed failed; retrying with text. Guild={GuildId}", guildId);
                pending.Message = await channel.SendMessageAsync(new DiscordMessageBuilder()
                    .WithContent(DiscordTextSanitizer.Truncate(prompt, 2000))
                    .AddActionRowComponent(menu));
            }

            token.ThrowIfCancellationRequested();

            var index = await selection.WaitAsync(TimeSpan.FromSeconds(45), token);

            if (index is null || !selection.IsCurrent || !sessions.IsCurrent(session))
            {
                return null;
            }

            var member = await message.Channel.Guild.GetMemberAsync(message.Author.Id)
                .WaitAsync(token);

            if (!selection.IsCurrent || !sessions.IsCurrent(session) || member.VoiceState?.Channel?.Id != session.Player.VoiceChannelId)
            {
                return null;
            }

            selected = true;
            return tracks[index.Value];
        }
        catch (TimeoutException)
        {
            return null;
        }
        finally
        {
            _pending.TryRemove(nonce, out _);

            if (pending.Message is not null)
            {
                try
                {
                    var closed = localization.Get(guildId,
                        selected ? LocalizationKeys.SearchPickerSelected : LocalizationKeys.SearchPickerClosed);

                    try
                    {
                        await pending.Message.ModifyAsync(new DiscordMessageBuilder()
                            .AddEmbed(responseBuilder.CreateEmbed(guildId, closed)));
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        logger.LogDebug(exception, "Picker cleanup embed failed; retrying with text. Guild={GuildId}", guildId);
                        await pending.Message.ModifyAsync(new DiscordMessageBuilder()
                            .WithContent(DiscordTextSanitizer.Truncate(closed, 2000)));
                    }
                }
                catch (Exception exception)
                {
                    logger.LogDebug(exception, "Picker cleanup failed. Guild={GuildId}", guildId);
                }
            }
        }
    }

    /// <inheritdoc />
    public async Task OnComponentInteractionAsync(DiscordClient client, ComponentInteractionCreatedEventArgs args)
    {
        if (!args.Id.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return;
        }

        var value = args.Id[Prefix.Length..];
        var nonce = value.Split(':')[0];

        if (!_pending.TryGetValue(nonce, out var pending)
            || !pending.Selection.IsCurrent
            || pending.Expires <= DateTimeOffset.UtcNow
            || args.Guild?.Id != pending.Session.GuildId
            || args.User.Id != pending.UserId
            || args.Message.Id != pending.Message?.Id
            || !sessions.IsCurrent(pending.Session))
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder()
                    .AddEmbed(responseBuilder.CreateEmbed(args.Guild?.Id,
                        localization.Get(args.Guild?.Id ?? 0, LocalizationKeys.SearchPickerDenied),
                        DiscordColor.Gold, LocalizationKeys.ResponseWarningTitle))
                    .AsEphemeral());
            return;
        }

        var member = await args.Guild.GetMemberAsync(args.User.Id);

        if (member.VoiceState?.ChannelId != pending.Session.Player.VoiceChannelId)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder()
                    .AddEmbed(responseBuilder.CreateEmbed(args.Guild.Id,
                        localization.Get(args.Guild.Id, LocalizationKeys.PlaybackWrongVoiceChannel),
                        DiscordColor.Red, LocalizationKeys.ResponseErrorTitle))
                    .AsEphemeral());
            return;
        }

        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);

        if (args.Values.Length == 1
            && int.TryParse(args.Values[0], NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            && index >= 0
            && index < pending.Tracks.Length)
        {
            pending.Selection.Choose(index);
        }
    }

    /// <summary>Bounds provider metadata to Discord component field limits.</summary>
    private static string Bound(string value, int length) => value.Length > length ? value[..(length - 3)] + "..." : value;

    /// <summary>Creates at most five real, bounded menu options with stable indices into the captured source results.</summary>
    internal static IReadOnlyList<DiscordSelectComponentOption> CreateOptions(IReadOnlyList<LavalinkTrack> tracks)
    {
        return tracks.Take(5)
            .Select((track, index) => new DiscordSelectComponentOption(
                Bound($"{index + 1}. {track.Author} - {track.Title}", 100),
                index.ToString(CultureInfo.InvariantCulture), Bound(track.Duration.ToString(), 100)))
            .ToArray();
    }
}
