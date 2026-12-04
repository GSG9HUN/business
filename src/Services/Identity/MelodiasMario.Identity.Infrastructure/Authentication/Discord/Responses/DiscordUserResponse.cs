using System.Text.Json.Serialization;

namespace MelodiasMario.Identity.Infrastructure.Authentication.Discord.Responses;

internal sealed class DiscordUserResponse
{
    public DiscordUserResponse()
    {
    }

    [JsonPropertyName("id")]
    public string Id
    {
        get;
        set;
    } = string.Empty;

    [JsonPropertyName("username")]
    public string Username
    {
        get;
        set;
    } = string.Empty;

    [JsonPropertyName("global_name")]
    public string? GlobalName
    {
        get;
        set;
    }

    [JsonPropertyName("avatar")]
    public string? Avatar
    {
        get;
        set;
    }
}
