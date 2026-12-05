using MelodiasMario.Identity.Core.Users.Models;

namespace MelodiasMario.Identity.Core.Profile.Models;

public sealed record ProfileDetails(UserProfile User, ProfileSettings Settings);
