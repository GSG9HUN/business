namespace MelodiasMario.Identity.Persistence.Language;

internal sealed class GuildLanguagePreferenceEntity
{
    public ulong GuildId
    {
        get;
        set;
    }

    public string LanguageCode
    {
        get;
        set;
    } = string.Empty;

    public DateTimeOffset UpdatedAtUtc
    {
        get;
        set;
    }
}
