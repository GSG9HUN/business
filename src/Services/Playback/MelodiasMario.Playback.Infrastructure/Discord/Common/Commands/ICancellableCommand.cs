using MelodiasMario.Playback.Host.Discord.Common.Adapters;

namespace MelodiasMario.Playback.Host.Discord.Common.Commands;

/// <summary>Forwards the interaction lifetime to commands that support cancellation.</summary>
public interface ICancellableCommand : ICommand
{
    Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken);
}
