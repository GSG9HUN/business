using System.Collections.Immutable;

namespace MelodiasMario.Playback.Core.PlaylistIntegration;

public sealed record PlaylistSelection(ulong GuildId, ulong UserId, long? PlaylistId, string? Name);

public sealed record OrderedPlaylist(ulong GuildId, long PlaylistId, string Name, ImmutableArray<OrderedTrack> Tracks);

public sealed record OrderedTrack(int OrderNumber, string Source, string TrackIdentifier, string TrackUri);
