namespace MelodiasMario.Playback.Core.Discovery;

/// <summary>Reads or changes the user's picker preference without transferring player or menu state.</summary>
public interface ISearchPickerClient
{
    Task<bool> ConfigurePickerAsync(ulong userId, bool? enabled, CancellationToken cancellationToken);
}
