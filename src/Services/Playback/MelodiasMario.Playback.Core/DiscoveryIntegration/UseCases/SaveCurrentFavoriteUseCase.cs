namespace MelodiasMario.Playback.Core.DiscoveryIntegration.UseCases;

/// <summary>Compare the displayed URI with one captured snapshot before handing that exact source to Discovery.</summary>
public sealed class SaveCurrentFavoriteUseCase(ICurrentTrackReader currentTrackReader, IDiscoveryClient discoveryClient)
{
    public async Task<SavedFavorite?> ExecuteAsync(ulong guildId, ulong userId, string expectedUri, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfZero(userId);
        ArgumentOutOfRangeException.ThrowIfZero(guildId);
        var seed = await currentTrackReader.CaptureAsync(guildId, cancellationToken);
        if (seed?.Uri is null || !string.Equals(seed.Uri, expectedUri, StringComparison.Ordinal))
        {
            return null;
        }

        return await discoveryClient.SaveAsync(userId, seed, cancellationToken);
    }
}
