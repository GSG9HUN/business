using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;

public sealed class TagUseCase(
    IUserValidationService users,
    IResponseBuilder responses)
{
    public async Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (users.IsBotUser(message))
        {
            return;
        }

        var guild = message.Channel.Guild;
        if (guild is null)
        {
            await responses.SendWarningAsync(message, LocalizationKeys.SlashCommandGuildOnly, cancellationToken);
            return;
        }

        var parts = (message.Content ?? string.Empty).Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            await responses.SendUsageAsync(message, CommandNames.Tag, cancellationToken);
            return;
        }

        var reference = parts[1].Trim();
        var members = await guild.GetAllMembersAsync().WaitAsync(cancellationToken);
        var target = members.FirstOrDefault(member => MatchesMember(member, reference));
        if (target is null)
        {
            await responses.SendWarningAsync(message, LocalizationKeys.TagCommandUserNotExistError, cancellationToken, reference);
            return;
        }

        await responses.SendSuccessAsync(message, LocalizationKeys.TagCommandResponse, cancellationToken, target.Mention);
    }

    private static bool MatchesMember(IDiscordMember member, string memberReference)
    {
        return string.Equals(member.Username, memberReference, StringComparison.OrdinalIgnoreCase)
            || string.Equals(member.Mention, memberReference, StringComparison.OrdinalIgnoreCase)
            || string.Equals(memberReference, $"<@{member.Id}>", StringComparison.OrdinalIgnoreCase)
            || string.Equals(memberReference, $"<@!{member.Id}>", StringComparison.OrdinalIgnoreCase)
            || ulong.TryParse(memberReference, out var memberId)
            && member.Id == memberId;
    }
}
