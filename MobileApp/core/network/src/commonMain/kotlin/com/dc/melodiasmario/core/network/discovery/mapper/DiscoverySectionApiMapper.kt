package com.dc.melodiasmario.core.network.discovery.mapper

import com.dc.melodiasmario.core.model.discovery.DiscoverySection

/** Encodes a shared discovery view as the corresponding existing HTTP endpoint segment. */
internal fun DiscoverySection.toApiPath(): String = when (this) {
    DiscoverySection.Recommendations -> "recommendations"
    DiscoverySection.Favorites -> "favorites"
    DiscoverySection.Lyrics -> "lyrics"
}
