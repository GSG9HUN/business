using MelodiasMario.Discovery.Core.Search;
using Npgsql;

namespace MelodiasMario.Discovery.Persistence.Search;

/// <summary>Single-statement writes preserve concurrent first-use and the full Discord identifier range.</summary>
public sealed class SearchSettingsRepository(NpgsqlDataSource dataSource) : ISearchSettingsRepository
{
    public async Task<bool> GetPickerAsync(ulong userId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT search_picker_enabled FROM public.user_music_settings WHERE user_id = $1");
        command.Parameters.AddWithValue((decimal)userId);
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    public async Task SetPickerAsync(ulong userId, bool enabled, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            INSERT INTO public.user_music_settings(user_id, search_picker_enabled) VALUES ($1, $2)
            ON CONFLICT (user_id) DO UPDATE SET search_picker_enabled = EXCLUDED.search_picker_enabled
            """);
        command.Parameters.AddWithValue((decimal)userId);
        command.Parameters.AddWithValue(enabled);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
