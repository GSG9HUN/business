using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

/// <summary>Checks the Playback storage registration and its isolated model.</summary>
public sealed class PlaybackStorageTests
{
    /// <summary>Includes the owner lease and streams while excluding tables owned by other services.</summary>
    [Fact]
    public async Task OwnerMapsOnlyPlaybackTablesAndHasNoSharedContext()
    {
        await using var provider = new ServiceCollection().AddLogging()
            .AddPlaybackStorage("Host=unused.invalid;Database=playback_db;Username=playback_runtime")
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var context = await provider.GetRequiredService<IDbContextFactory<PlaybackDbContext>>().CreateDbContextAsync();
        string[] tables =
        [
            "bot_control_commands", "filter_preset", "guild_bot_status", "guild_data", "guild_music_control_settings",
            "guild_music_settings", "guild_playback_state", "guild_queue_item",
            "lavalink_owner", "playback_batch_items", "playback_batches",
            "playback_outbox", "playback_stream_versions", "playback_streams"
        ];
        var mappedTables = context.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName())
            .OfType<string>()
            .Order(StringComparer.Ordinal);
        Assert.Equal(tables, mappedTables);
        Assert.NotNull(provider.GetRequiredService<IQueueRepository>());
        Assert.NotNull(provider.GetRequiredService<IPlaybackView>());
    }
}
