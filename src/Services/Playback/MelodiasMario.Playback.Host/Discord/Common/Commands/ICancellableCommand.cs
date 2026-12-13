using DC_bot.Interface.Discord;

namespace DC_bot.Interface;

/// <summary>Forwards the interaction lifetime to commands that support cancellation.</summary>
public interface ICancellableCommand : ICommand
{
    Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken);
}
