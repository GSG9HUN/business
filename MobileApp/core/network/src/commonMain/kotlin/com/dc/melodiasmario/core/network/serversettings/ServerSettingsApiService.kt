package com.dc.melodiasmario.core.network.serversettings

import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.network.botcontrol.dto.BotControlCommandDto
import com.dc.melodiasmario.core.network.serversettings.dto.ServerSettingsChangeDto
import com.dc.melodiasmario.core.network.serversettings.dto.ServerSettingsDto
import io.ktor.client.HttpClient
import io.ktor.client.call.body
import io.ktor.client.request.get
import io.ktor.client.request.header
import io.ktor.client.request.post
import io.ktor.client.request.setBody
import io.ktor.http.ContentType
import io.ktor.http.contentType
import org.koin.core.annotation.Property
import org.koin.core.annotation.Single

/** Typed authenticated HTTP transport for guild music preferences. */
@Single
class ServerSettingsApiService(
    @Property(value = AppConstants.Properties.API_BASE_URL)
    private val baseUrl: String,
    private val httpClient: HttpClient
) {

    /** Reads a guild's current preferences and available roles. */
    suspend fun getServerSettings(accessToken: String, guildId: String): ServerSettingsDto {
        return httpClient.get(urlString = "$baseUrl/guilds/$guildId/music-settings") {
            header(key = "Authorization", value = "Bearer $accessToken")
        }.body<ServerSettingsDto>()
    }

    /** Enqueues an update and returns its durable identity. */
    suspend fun update(accessToken: String, guildId: String, change: ServerSettingsChangeDto): BotControlCommandDto {
        return httpClient.post(urlString = "$baseUrl/guilds/$guildId/music-settings") {
            header(key = "Authorization", value = "Bearer $accessToken")
            contentType(type = ContentType.Application.Json)
            setBody(body = change)
        }.body<BotControlCommandDto>()
    }
}
