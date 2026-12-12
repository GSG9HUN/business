# Discovery settings

`IDiscoverySettingsRepository` stores the guild autoplay preference owned by Playback. Missing preferences default to false.

Discovery Core owns `Favorites/IFavoriteRepository` and `Search/ISearchSettingsRepository`. The transitional adapters live in `DC bot.Persistence/Repositories/Discovery`.
