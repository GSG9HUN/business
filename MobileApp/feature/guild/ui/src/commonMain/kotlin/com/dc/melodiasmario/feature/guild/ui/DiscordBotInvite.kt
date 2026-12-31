package com.dc.melodiasmario.feature.guild.ui

/**
 * Provides the Discord installation URL for the mobile application.
 */
internal object DiscordBotInvite {

    private const val APPLICATION_ID = "1309813683278450738"
    private const val PERMISSIONS = 3230784

    const val URL =
        "https://discord.com/oauth2/authorize?client_id=$APPLICATION_ID&permissions=$PERMISSIONS"
}
