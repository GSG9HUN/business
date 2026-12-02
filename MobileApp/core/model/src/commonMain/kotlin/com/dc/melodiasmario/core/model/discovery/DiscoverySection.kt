package com.dc.melodiasmario.core.model.discovery

/** Available discovery views shared by UI, domain and data, independently of HTTP path spelling. */
enum class DiscoverySection {
    /** Tracks suggested for current playback. */
    Recommendations,
    /** The user's saved tracks. */
    Favorites,
    /** Lyrics for current playback. */
    Lyrics
}
