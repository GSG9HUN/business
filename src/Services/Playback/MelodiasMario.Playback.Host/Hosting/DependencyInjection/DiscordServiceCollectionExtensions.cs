using DSharpPlus;
using DSharpPlus.Clients;
using DSharpPlus.Extensions;
using DSharpPlus.Net.Gateway;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Common.Reactions;
using MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

/// <summary>
/// Registers the discord runtime dependencies at the composition root.
/// </summary>
public static class DiscordServiceCollectionExtensions
{

    /// <summary>
    /// Registers the discord runtime dependencies with the shared service collection.
    /// </summary>
    /// <param name="services">The services supplied for this operation.</param>
    /// <param name="discordToken">The discord token supplied for this operation.</param>
    /// <returns>The service collection with these registrations, allowing further composition.</returns>
    public static IServiceCollection AddDiscordRuntime(this IServiceCollection services, string discordToken)
    {
        services.AddDiscordClient(discordToken, DiscordIntents.All);
        AddGatewayResume(services);
        return services.ConfigureEventHandlers(builder =>
        {
            builder.HandleSocketOpened((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnSocketOpened(client, args));
            builder.HandleSocketClosed((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnSocketClosed(client, args));
            builder.HandleSessionCreated((client, args) =>
            {
                var shards = client.ServiceProvider.GetRequiredService<IShardOrchestrator>();
                client.ServiceProvider.GetRequiredService<GuildMembershipWorker>()
                    .Ready(args.ShardId, shards.TotalShardCount, args.GuildIds);
                return client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>().OnClientReady(client, args);
            });
            builder.HandleSessionResumed((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnSessionResumed(client, args));
            builder.HandleZombied((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnZombied(client, args));
            builder.HandleGuildCreated((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnGuildAvailable(client, args));
            builder.HandleGuildAvailable((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnGuildAvailable(client, args));
            builder.HandleGuildDeleted((client, args) =>
            {
                client.ServiceProvider.GetRequiredService<GuildMembershipWorker>().Deleted(args.Guild.Id, args.Unavailable);
                return Task.CompletedTask;
            });
            builder.HandleVoiceStateUpdated((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnVoiceStateUpdated(client, args));
            builder.HandleVoiceServerUpdated((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnVoiceServerUpdated(client, args));
            builder.HandleUnknownEvent((client, args) => client.ServiceProvider.GetRequiredService<DiscordClientEventHandler>()
                .OnUnknownEvent(client, args));
            builder.HandleComponentInteractionCreated(async (client, args) =>
            {
                await client.ServiceProvider.GetRequiredService<DiscordPaginationService>()
                    .OnComponentInteractionAsync(client, args);
                await client.ServiceProvider.GetRequiredService<ISearchPickerHandler>()
                    .OnComponentInteractionAsync(client, args);
            });
            builder.HandleMessageCreated((client, args) => client.ServiceProvider.GetRequiredService<CommandHandlerService>()
                .HandleEventAsync(client, args));
            builder.HandleMessageReactionAdded((client, args) => client.ServiceProvider.GetRequiredService<ReactionHandlerService>()
                .HandleEventAsync(client, args));
            builder.HandleMessageReactionRemoved((client, args) => client.ServiceProvider.GetRequiredService<ReactionHandlerService>()
                .HandleEventAsync(client, args));
        });
    }

    internal static void AddGatewayResume(IServiceCollection services)
    {
        var original = services.Last(d => d.ServiceType == typeof(ITransportService) && !d.IsKeyedService);
        services.Remove(original);
        services.Add(ServiceDescriptor.Describe(typeof(ITransportService), provider =>
        {
            var transport = original.ImplementationFactory?.Invoke(provider)
                ?? ActivatorUtilities.CreateInstance(provider, original.ImplementationType!);
            return new GatewayResumeTransport((ITransportService)transport,
                provider.GetRequiredService<ILogger<GatewayResumeTransport>>());
        }, original.Lifetime));
    }
}
