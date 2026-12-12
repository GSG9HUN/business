using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Playback.Core.Discovery;

namespace DC_bot.Service.Music.Discovery;

internal sealed class LocalSearchPickerClient(ConfigureSearchPickerUseCase configureSearchPickerUseCase) : ISearchPickerClient
{
    public Task<bool> ConfigurePickerAsync(ulong userId, bool? enabled, CancellationToken cancellationToken)
    {
        return configureSearchPickerUseCase.ExecuteAsync(userId, enabled, cancellationToken);
    }
}
