package com.dc.melodiasmario.core.data.discovery

import com.dc.melodiasmario.core.data.auth.AuthorizedSessionProvider
import com.dc.melodiasmario.core.domain.discovery.DiscoveryRepository
import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import com.dc.melodiasmario.core.network.discovery.DiscoveryRemoteDataSource
import org.koin.core.annotation.Single

/** Coordinates authenticated discovery transport using the existing session refresh boundary. */
@Single(binds = [DiscoveryRepository::class])
class DiscoveryRepositoryImpl(
    private val discoveryRemoteDataSource: DiscoveryRemoteDataSource,
    private val authorizedSessionProvider: AuthorizedSessionProvider
) : DiscoveryRepository {
    override suspend fun load(guildId: String, section: DiscoverySection, page: Int): DiscoveryPage {
        return discoveryRemoteDataSource.load(
            accessToken = authorizedSessionProvider.getValidSession(),
            guildId = guildId,
            section = section,
            page = page
        )
    }

    override suspend fun getCurrentFavorite(guildId: String): DiscoveryPage {
        return discoveryRemoteDataSource.getCurrentFavorite(
            accessToken = authorizedSessionProvider.getValidSession(),
            guildId = guildId
        )
    }

    override suspend fun saveCurrent(guildId: String, expectedUri: String): DiscoveryPage {
        return discoveryRemoteDataSource.save(
            accessToken = authorizedSessionProvider.getValidSession(),
            guildId = guildId,
            expectedUri = expectedUri
        )
    }

    override suspend fun remove(guildId: String, favoriteId: String) {
        discoveryRemoteDataSource.remove(
            accessToken = authorizedSessionProvider.getValidSession(),
            guildId = guildId,
            favoriteId = favoriteId
        )
    }
}
