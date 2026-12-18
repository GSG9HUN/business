using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Queue;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.AudioEffects;

/// <summary>Stores guild-local presets with serializable conflict handling and explicit overwrite semantics.</summary>
/// <param name="factory">Creates independent EF contexts.</param>
public sealed class FilterPresetRepository(IDbContextFactory<PlaybackDbContext> factory)
    : IAudioEffectPresetRepository
{
    /// <inheritdoc />
    public async Task<int> CountAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.FilterPresets.CountAsync(item => item.GuildId == guildId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> SaveAsync(
        ulong guildId,
        string name,
        int schemaVersion,
        string definitionJson,
        ulong updatedBy,
        bool overwrite,
        CancellationToken cancellationToken = default)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, async (db, token) =>
        {
            var item = await db.FilterPresets.SingleOrDefaultAsync(
                value => value.GuildId == guildId && value.Name == name, token);

            if (item is not null && !overwrite)
            {
                return false;
            }

            if (item is null)
            {
                item = new FilterPresetEntity { GuildId = guildId, Name = name };
                db.FilterPresets.Add(item);
            }

            item.SchemaVersion = schemaVersion;
            item.DefinitionJson = definitionJson;
            item.UpdatedBy = updatedBy;
            item.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(token);

            await PlaybackRealtimeNotifier.NotifyAudioEffectsUpdatedAsync(
                db,
                guildId,
                MobileRealtimeEventNames.AudioEffectPresetsChanged,
                token
            );

            return true;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FilterPresetRecord?> GetAsync(ulong guildId, string name,
        CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var item = await db.FilterPresets.AsNoTracking()
            .SingleOrDefaultAsync(value => value.GuildId == guildId && value.Name == name, cancellationToken);
        return item is null ? null : Map(item);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FilterPresetRecord>> ListAsync(
        ulong guildId,
        int page,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var items = await db.FilterPresets.AsNoTracking()
            .Where(item => item.GuildId == guildId)
            .OrderBy(item => item.Name)
            .Skip(checked((page - 1) * 10))
            .Take(10)
            .ToListAsync(cancellationToken);
        return items.Select(Map)
            .ToArray();
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(ulong guildId, string name, CancellationToken cancellationToken = default)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, async (db, token) =>
        {
            var item = await db.FilterPresets.SingleOrDefaultAsync(
                value => value.GuildId == guildId && value.Name == name, token);

            if (item is null)
            {
                return false;
            }

            db.FilterPresets.Remove(item);
            await db.SaveChangesAsync(token);

            await PlaybackRealtimeNotifier.NotifyAudioEffectsUpdatedAsync(
                db,
                guildId,
                MobileRealtimeEventNames.AudioEffectPresetsChanged,
                token
            );
            return true;
        }, cancellationToken);
    }

    /// <summary>Maps tracked values to the SDK-independent contract.</summary>
    private static FilterPresetRecord Map(FilterPresetEntity item) =>
        new(item.Name, item.SchemaVersion, item.DefinitionJson, item.UpdatedBy, item.UpdatedAtUtc);
}
