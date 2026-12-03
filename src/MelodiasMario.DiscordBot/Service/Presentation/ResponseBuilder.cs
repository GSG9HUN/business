using DSharpPlus.Entities;
using MelodiasMario.Configuration;
using MelodiasMario.Constants;
using MelodiasMario.Interface.Core;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.Playback.Models;
using MelodiasMario.Interface.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Interface.Service.Music.Tracks;
using MelodiasMario.Interface.Service.Persistence.Models.Queue;
using MelodiasMario.Interface.Service.Presentation;
using MelodiasMario.Interface.Service.Presentation.Models;
using MelodiasMario.Presentation.Embeds;
using MelodiasMario.Presentation.Messaging;
using MelodiasMario.Presentation.Pagination;
using MelodiasMario.Presentation.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace MelodiasMario.Service.Presentation;

/// <summary>Preserves the command response contract while delegating rendering and delivery responsibilities.</summary>
public class ResponseBuilder : IResponseBuilder
{
    /// <summary>The approved success accent.</summary>
    public static readonly DiscordColor SuccessColor = DiscordEmbedFactory.SuccessColor;

    /// <summary>The approved warning accent.</summary>
    public static readonly DiscordColor WarningColor = DiscordEmbedFactory.WarningColor;

    /// <summary>The approved error accent.</summary>
    public static readonly DiscordColor ErrorColor = DiscordEmbedFactory.ErrorColor;

    /// <summary>The approved information accent.</summary>
    public static readonly DiscordColor InfoColor = DiscordEmbedFactory.InfoColor;

    private const string HistoryTimestampFormat = "yyyy-MM-dd HH:mm 'UTC'";

    private readonly ILocalizationService _localization;
    private readonly DiscordEmbedFactory _embedFactory;
    private readonly DiscordResponseSender _responseSender;
    private readonly DiscordResultPresenter _resultPresenter;
    private readonly PlaylistPageBuilder _playlistPageBuilder;
    private readonly QueuePageBuilder _queuePageBuilder;

    /// <summary>Retains the original constructor contract for existing command response consumers.</summary>
    /// <param name="localization">Resolves localized page and response text.</param>
    /// <param name="logger">Logs failed deliveries using the established category.</param>
    /// <param name="botSettings">Supplies configured command-prefix settings.</param>
    /// <param name="commandRegistry">Resolves canonical command names for usage.</param>
    public ResponseBuilder(
        ILocalizationService localization,
        ILogger<ResponseBuilder>? logger = null,
        IOptions<BotSettings>? botSettings = null,
        ICommandRegistry? commandRegistry = null
    ) : this(
        localization,
        logger,
        botSettings,
        commandRegistry,
        embedFactory: null,
        responseSender: null,
        resultPresenter: null,
        playlistPageBuilder: null,
        queuePageBuilder: null
    )
    {
    }

    /// <summary>Constructs the compatibility facade with optional shared presenters.</summary>
    /// <param name="localization">Resolves localized page and response text.</param>
    /// <param name="logger">Logs failed deliveries using the established category.</param>
    /// <param name="botSettings">Supplies configured command-prefix settings.</param>
    /// <param name="commandRegistry">Resolves canonical command names for usage.</param>
    /// <param name="embedFactory">Optional shared embed factory from composition.</param>
    /// <param name="responseSender">Optional shared delivery adapter from composition.</param>
    /// <param name="resultPresenter">Optional shared result presenter from composition.</param>
    /// <param name="playlistPageBuilder">Optional shared playlist formatter from composition.</param>
    /// <param name="queuePageBuilder">Optional shared queue formatter from composition.</param>
    public ResponseBuilder(
        ILocalizationService localization,
        ILogger<ResponseBuilder>? logger,
        IOptions<BotSettings>? botSettings,
        ICommandRegistry? commandRegistry,
        DiscordEmbedFactory? embedFactory,
        DiscordResponseSender? responseSender,
        DiscordResultPresenter? resultPresenter,
        PlaylistPageBuilder? playlistPageBuilder,
        QueuePageBuilder? queuePageBuilder
    )
    {
        _localization = localization;
        _playlistPageBuilder = playlistPageBuilder ?? new PlaylistPageBuilder(localization);
        _queuePageBuilder = queuePageBuilder ?? new QueuePageBuilder(localization);
        _embedFactory = embedFactory ?? new DiscordEmbedFactory(localization, botSettings);
        _responseSender = responseSender ?? new DiscordResponseSender(localization, logger);
        _resultPresenter = resultPresenter ?? new DiscordResultPresenter(
            localization,
            _embedFactory,
            _responseSender,
            new DiscordResponseTitleResolver(botSettings),
            botSettings,
            commandRegistry
        );
    }

    /// <inheritdoc />
    public PaginationRequest BuildPlaylistPages(ulong guildId, ViewPlaylistResult result)
    {
        return _playlistPageBuilder.BuildPlaylistPages(guildId, result);
    }

    /// <inheritdoc />
    public PaginationRequest BuildQueuePages(ulong guildId, IReadOnlyCollection<ILavaLinkTrack> tracks, ILavaLinkTrack? current)
    {
        return _queuePageBuilder.BuildQueuePages(guildId, tracks, current);
    }

    /// <inheritdoc />
    public Task SendHistoryAsync(
        IDiscordMessage message,
        IReadOnlyCollection<PlaybackBatchRecord> batches,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guildId = message.Channel.Guild.Id;
        var rows = batches.Select(batch =>
        {
            var status = _localization.Get(
                guildId,
                batch.CompletedAtUtc is null
                ? LocalizationKeys.HistoryCommandActive : LocalizationKeys.HistoryCommandCompleted
            );
            var entry = _localization.Get(
                guildId,
                LocalizationKeys.HistoryCommandEntry,
                batch.TrackCount,
                batch.CreatedAtUtc.ToString(HistoryTimestampFormat, CultureInfo.InvariantCulture)
            );
            return $"**#{batch.Id} · {status}**\n{entry}";
        });
        return _responseSender.SafeRespondAsync(
            message,
            CreateEmbed(guildId, string.Join("\n\n", rows), DiscordColor.Azure, LocalizationKeys.HistoryCommandTitle),
            nameof(SendHistoryAsync),
            cancellationToken
        );
    }

    /// <inheritdoc />
    public Task SendValidationErrorAsync(IDiscordMessage message, string errorKey, CancellationToken cancellationToken = default)
    {
        return _resultPresenter.SendValidationErrorAsync(message, errorKey, cancellationToken);
    }

    /// <inheritdoc />
    public Task SendUsageAsync(IDiscordMessage message, string commandName, CancellationToken cancellationToken = default)
    {
        return _resultPresenter.SendUsageAsync(message, commandName, cancellationToken);
    }

    /// <inheritdoc />
    public Task SendSuccessAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        return _resultPresenter.SendSuccessAsync(message, localizationKey, cancellationToken, args);
    }

    /// <inheritdoc />
    public Task SendSuccessAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return _resultPresenter.SendSuccessAsync(message, localizationKey, args);
    }

    /// <inheritdoc />
    public Task SendWarningAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        return _resultPresenter.SendWarningAsync(message, localizationKey, cancellationToken, args);
    }

    /// <inheritdoc />
    public Task SendWarningAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return _resultPresenter.SendWarningAsync(message, localizationKey, args);
    }

    /// <inheritdoc />
    public Task SendErrorAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        return _resultPresenter.SendErrorAsync(message, localizationKey, cancellationToken, args);
    }

    /// <inheritdoc />
    public Task SendErrorAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return _resultPresenter.SendErrorAsync(message, localizationKey, args);
    }

    /// <inheritdoc />
    public DiscordEmbed CreateValidationEmbed(ulong? guildId, string errorKey)
    {
        return _embedFactory.CreateValidationEmbed(guildId, errorKey);
    }

    /// <inheritdoc />
    public Task SendInfoAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        return _resultPresenter.SendInfoAsync(message, localizationKey, cancellationToken, args);
    }

    /// <inheritdoc />
    public Task SendInfoAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return _resultPresenter.SendInfoAsync(message, localizationKey, args);
    }

    /// <inheritdoc />
    public Task SendPlaybackResultAsync(
        IDiscordMessage message,
        PlaybackControlResult result,
        CancellationToken cancellationToken = default
    )
    {
        return _resultPresenter.SendPlaybackResultAsync(message, result, cancellationToken);
    }

    /// <inheritdoc />
    public DiscordEmbed CreateEmbed(
        ulong? guildId,
        string description,
        DiscordColor? color = null,
        string? titleKey = null,
        string? footerKey = null
    )
    {
        return _embedFactory.CreateEmbed(guildId, description, color, titleKey, footerKey);
    }
}
