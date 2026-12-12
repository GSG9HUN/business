namespace DC_bot.Interface.Service.Persistence.Discovery;

/// <summary>Stores guild autoplay preferences.</summary>
public interface IDiscoverySettingsRepository
{

    /// <summary>Reads the guild autoplay preference, defaulting to false.</summary>
    Task<bool> GetAutoplayAsync(ulong guildId, CancellationToken cancellationToken = default);

    /// <summary>Saves the guild autoplay preference.</summary>
    Task SetAutoplayAsync(ulong guildId, bool enabled, CancellationToken cancellationToken = default);
}
