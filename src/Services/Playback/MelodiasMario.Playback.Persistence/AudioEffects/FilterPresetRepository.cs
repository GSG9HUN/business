using System.Linq.Expressions;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Queue;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.AudioEffects;

/// <summary>Stores guild-local presets with serializable conflict handling and explicit overwrite semantics.</summary>
/// <param name="factory">Creates independent EF contexts.</param>
public sealed class FilterPresetRepository(IDbContextFactory<PlaybackDbContext> factory)
    : IAudioEffectPresetRepository
{
    private static readonly Expression<Func<FilterPresetEntity, FilterPresetRecord>> Projection = preset =>
        new FilterPresetRecord(preset.Name, preset.SchemaVersion, preset.DefinitionJson, preset.UpdatedBy, preset.UpdatedAtUtc);

    /// <inheritdoc />
    public async Task<int> CountAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.FilterPresets.CountAsync(item => item.GuildId == guildId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> SaveAsync(ulong guildId, string name, int schemaVersion, string definitionJson, ulong updatedBy, bool overwrite, CancellationToken cancellationToken = default)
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

            await PlaybackRealtimeNotifier.NotifyAudioEffectPresetsUpdatedAsync(db, guildId, token);

            return true;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FilterPresetRecord?> GetAsync(ulong guildId, string name, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.FilterPresets.AsNoTracking()
            .Where(preset => preset.GuildId == guildId && preset.Name == name)
            .Select(Projection)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FilterPresetRecord>> ListAsync(ulong guildId, int page, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.FilterPresets.AsNoTracking()
            .Where(item => item.GuildId == guildId)
            .OrderBy(item => item.Name)
            .Skip(checked((page - IAudioEffectPresetRepository.FirstPage) * IAudioEffectPresetRepository.PageSize))
            .Take(IAudioEffectPresetRepository.PageSize)
            .Select(Projection)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(ulong guildId, string name, CancellationToken cancellationToken = default)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, async (db, token) =>
        {
            var deleted = await db.FilterPresets.Where(preset => preset.GuildId == guildId && preset.Name == name)
                .ExecuteDeleteAsync(token);

            if (deleted == 0)
            {
                return false;
            }

            await PlaybackRealtimeNotifier.NotifyAudioEffectPresetsUpdatedAsync(db, guildId, token);

            return true;
        }, cancellationToken);
    }
}
