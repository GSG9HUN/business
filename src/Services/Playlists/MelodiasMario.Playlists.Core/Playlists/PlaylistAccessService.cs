namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Bounds request-local access by the observation time, premium expiry and configured lifetime.</summary>
public sealed class PlaylistAccessService(IPlaylistAccessReader playlistAccessReader, TimeSpan admissionLifetime)
{
    private (ulong GuildId, ulong UserId, bool RequireMembership) _subject;
    private PlaylistAdmission? _current;

    /// <summary>Refreshes expired grants before the caller enters the write transaction.</summary>
    public async Task<PlaylistAdmission> CheckAsync(
        ulong guildId,
        ulong userId,
        bool requireMembership,
        CancellationToken cancellationToken
    )
    {
        var now = DateTimeOffset.UtcNow;
        var subject = (guildId, userId, requireMembership);

        if (_current is not null
            && _subject == subject
            && _current.ValidUntilUtc > now)
        {
            return _current;
        }

        var grant = await playlistAccessReader.ReadAsync(guildId, userId, cancellationToken)
            ?? throw new PlaylistAccessException(PlaylistAccessFailure.GuildNotFound);
        var deadline = grant.CheckedAtUtc + admissionLifetime;

        if (deadline > now + admissionLifetime)
        {
            deadline = now + admissionLifetime;
        }

        if (grant.IsPremium
            && grant.PremiumUntilUtc is { } expiry
            && expiry < deadline)
        {
            deadline = expiry;
        }

        if (deadline <= DateTimeOffset.UtcNow)
        {
            throw new PlaylistAccessException(PlaylistAccessFailure.Expired);
        }

        if (requireMembership && !grant.IsMember)
        {
            throw new PlaylistAccessException(PlaylistAccessFailure.MembershipRequired);
        }

        if (requireMembership && !grant.IsPremium)
        {
            throw new PlaylistAccessException(PlaylistAccessFailure.PremiumRequired);
        }

        _subject = subject;
        _current = new PlaylistAdmission(grant.IsPremium, deadline);
        return _current;
    }
}
