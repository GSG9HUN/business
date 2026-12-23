package com.dc.melodiasmario.core.network.botcontrol

import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.network.botcontrol.dto.BotControlCommandStatusDto
import io.ktor.client.HttpClient
import io.ktor.client.call.body
import io.ktor.client.request.get
import io.ktor.client.request.header
import io.ktor.http.HttpHeaders
import org.koin.core.annotation.Property
import org.koin.core.annotation.Single

/** Reads the execution status of accepted bot commands. */
@Single
class BotControlApiService(
    @Property(value = AppConstants.Properties.API_BASE_URL)
    private val baseUrl: String,
    private val httpClient: HttpClient
) {

    /** Returns the current status of an authenticated user's command. */
    suspend fun getCommandStatus(
        accessToken: String,
        commandId: String
    ): BotControlCommandStatusDto {
        return httpClient.get(urlString = "$baseUrl/commands/$commandId") {
            header(
                key = HttpHeaders.Authorization,
                value = "Bearer $accessToken"
            )
        }
            .body<BotControlCommandStatusDto>()
    }
}
