using DSharpPlus.Commands;
using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Common.Commands;

/// <summary>
/// Adapts slash interaction context data and operations to the bot&apos;s Discord boundary.
/// </summary>
public class SlashInteractionContextWrapper : ISlashInteractionContext
{
    private readonly ISlashCommandContextAdapter _context;
    private bool _hasResponded;

    /// <summary>
    /// Initializes SlashInteractionContextWrapper with the supplied dependencies and settings.
    /// </summary>
    /// <param name="context">The context supplied for this operation.</param>
    public SlashInteractionContextWrapper(CommandContext context) : this(new DSharpPlusSlashCommandContextAdapter(context))
    {
    }

    /// <summary>
    /// Initializes SlashInteractionContextWrapper with the supplied dependencies and settings.
    /// </summary>
    /// <param name="context">The slash command context adapter dependency used by this boundary.</param>
    internal SlashInteractionContextWrapper(ISlashCommandContextAdapter context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public ulong? GuildId => _context.Guild?.Id;

    /// <inheritdoc />
    public IDiscordGuild? Guild => _context.Guild is null ? null : new DiscordGuildWrapper(_context.Guild);

    /// <inheritdoc />
    public IDiscordChannel Channel => new DiscordChannelWrapper(_context.Channel, guild: _context.Guild);

    /// <inheritdoc />
    public IDiscordUser User => new DiscordUserWrapper(_context.User);

    /// <inheritdoc />
    public IDiscordMember? Member => _context.Member is null ? null : new DiscordMemberWrapper(_context.Member);

    /// <inheritdoc />
    public bool IsDeferred
    {
        get; private set;
    }

    /// <inheritdoc />
    public bool HasResponded
    {
        get => _hasResponded || _context.HasResponded;
        private set => _hasResponded = value;
    }

    /// <summary>
    /// Acknowledges an interaction so its response can be completed after command execution.
    /// </summary>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task DeferAsync()
    {
        if (IsDeferred || HasResponded)
        {
            return;
        }

        await _context.DeferResponseAsync();
        IsDeferred = true;
    }

    /// <summary>
    /// Sends a response through the wrapped message or interaction boundary.
    /// </summary>
    /// <param name="message">The message supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task RespondAsync(string message)
    {
        if (IsDeferred && !HasResponded)
        {
            await _context.EditResponseAsync(message);
        }
        else if (!HasResponded)
        {
            await _context.RespondAsync(message);
        }
        else
        {
            await _context.FollowupAsync(message);
        }

        HasResponded = true;
    }

    /// <summary>
    /// Sends a response through the wrapped message or interaction boundary.
    /// </summary>
    /// <param name="embed">The embed supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task RespondAsync(DiscordEmbed embed)
    {
        try
        {
            if (IsDeferred && !HasResponded)
            {
                await _context.EditResponseAsync(embed);
            }
            else if (!HasResponded)
            {
                await _context.RespondAsync(embed);
            }
            else
            {
                await _context.FollowupAsync(embed);
            }

        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception) when (!HasResponded)
        {
            var text = string.IsNullOrWhiteSpace(embed.Description) ? embed.Title : embed.Description;

            if (string.IsNullOrWhiteSpace(text))
            {
                throw;
            }

            await RespondAsync(DiscordTextSanitizer.Truncate(text, 2000));
            return;
        }

        HasResponded = true;
    }

    /// <inheritdoc />
    public async Task<DiscordMessage> RespondWithComponentsAsync(DiscordMessageBuilder builder)
    {
        try
        {
            var response = await _context.RespondWithComponentsAsync(builder, IsDeferred && !HasResponded, HasResponded);
            HasResponded = true;
            return response;
        }
        finally
        {
            // A successful send remains acknowledged even if retrieving its message fails.
            HasResponded |= _context.HasResponded;
        }
    }

    /// <summary>
    /// Creates a synthetic command message whose responses are delivered through the wrapped slash interaction.
    /// </summary>
    /// <param name="commandName">The command name supplied for this operation.</param>
    /// <param name="argument">The argument supplied for this operation.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    public IDiscordMessage CreateMessage(string commandName, string? argument = null)
    {
        return new SlashInteractionMessageWrapper(string.IsNullOrWhiteSpace(argument) ? commandName : $"{commandName} {argument}", this);
    }

    /// <summary>
    /// Represents the d sharp plus slash command context adapter boundary and its associated operation data.
    /// </summary>
    /// <param name="context">The context supplied for this operation.</param>
    private sealed class DSharpPlusSlashCommandContextAdapter(CommandContext context) : ISlashCommandContextAdapter
    {
        /// <inheritdoc />
        public bool HasResponded
        {
            get; private set;
        }

        /// <inheritdoc />
        public async Task<DiscordMessage> RespondWithComponentsAsync(DiscordMessageBuilder builder, bool edit, bool followup)
        {
            if (followup)
            {
                var response = await context.FollowupAsync(builder);
                HasResponded = true;
                return response;
            }

            if (edit)
            {
                await context.EditResponseAsync(builder);
            }
            else
            {
                await context.RespondAsync(builder);
            }

            HasResponded = true;
            return await GetComponentResponseAsync(builder);
        }

        /// <summary>Retrieves an accepted response and removes orphaned controls if its message cannot be resolved.</summary>
        private async Task<DiscordMessage> GetComponentResponseAsync(DiscordMessageBuilder builder)
        {
            try
            {
                return await context.GetResponseAsync()
                    ?? throw new InvalidOperationException("Discord did not return the sent response.");
            }
            catch (Exception lookupException)
            {
                try
                {
                    // Editing the known interaction response does not require its channel message ID.
                    var contentComponents = builder.Components.Where(component =>
                            component is DiscordContainerComponent or DiscordTextDisplayComponent)
                        .ToArray();
                    builder.ClearComponents();

                    foreach (var component in contentComponents)
                    {
                        switch (component)
                        {
                            case DiscordContainerComponent container:
                                builder.AddContainerComponent(container);
                                break;
                            case DiscordTextDisplayComponent text:
                                builder.AddTextDisplayComponent(text);
                                break;
                        }
                    }

                    await context.EditResponseAsync(builder);
                }
                catch (Exception cleanupException)
                {
                    lookupException.Data["ComponentCleanupException"] = cleanupException;
                }

                throw;
            }
        }

        public DiscordGuild? Guild => context.Guild;
        public DiscordChannel Channel => context.Channel;
        public DiscordUser User => context.User;
        public DiscordMember? Member => context.Member;

        /// <summary>
        /// Defers a slash response using the requested visibility policy.
        /// </summary>
        /// <returns>A task representing completion of this operation.</returns>
        public Task DeferResponseAsync()
        {
            return context.DeferResponseAsync()
                .AsTask();
        }

        /// <summary>
        /// Sends a response through the wrapped message or interaction boundary.
        /// </summary>
        /// <param name="message">The message supplied for this operation.</param>
        /// <returns>A task representing completion of this operation.</returns>
        public Task RespondAsync(string message)
        {
            return context.RespondAsync(message)
                .AsTask();
        }

        /// <summary>
        /// Sends a response through the wrapped message or interaction boundary.
        /// </summary>
        /// <param name="embed">The embed supplied for this operation.</param>
        /// <returns>A task representing completion of this operation.</returns>
        public Task RespondAsync(DiscordEmbed embed)
        {
            return context.RespondAsync(embed)
                .AsTask();
        }

        /// <summary>
        /// Updates the previously acknowledged interaction response.
        /// </summary>
        /// <param name="message">The message supplied for this operation.</param>
        /// <returns>A task representing completion of this operation.</returns>
        public Task EditResponseAsync(string message)
        {
            return context.EditResponseAsync(message)
                .AsTask();
        }

        /// <summary>
        /// Updates the previously acknowledged interaction response.
        /// </summary>
        /// <param name="embed">The embed supplied for this operation.</param>
        /// <returns>A task representing completion of this operation.</returns>
        public Task EditResponseAsync(DiscordEmbed embed)
        {
            return context.EditResponseAsync(embed)
                .AsTask();
        }

        /// <summary>
        /// Sends a follow-up message after interaction acknowledgement.
        /// </summary>
        /// <param name="message">The message supplied for this operation.</param>
        /// <returns>A task representing completion of this operation.</returns>
        public Task FollowupAsync(string message)
        {
            return context.FollowupAsync(message)
                .AsTask();
        }

        /// <summary>
        /// Sends a follow-up message after interaction acknowledgement.
        /// </summary>
        /// <param name="embed">The embed supplied for this operation.</param>
        /// <returns>A task representing completion of this operation.</returns>
        public Task FollowupAsync(DiscordEmbed embed)
        {
            return context.FollowupAsync(embed)
                .AsTask();
        }
    }
}
