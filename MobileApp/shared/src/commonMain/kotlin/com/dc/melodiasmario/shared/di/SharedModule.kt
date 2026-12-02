package com.dc.melodiasmario.shared.di

import com.dc.melodiasmario.core.di.CoreModule
import com.dc.melodiasmario.feature.audioeffect.di.AudioEffectModule
import com.dc.melodiasmario.feature.currenttrack.di.CurrentTrackModule
import com.dc.melodiasmario.feature.discovery.di.DiscoveryModule
import com.dc.melodiasmario.feature.guild.di.GuildModule
import com.dc.melodiasmario.feature.login.di.LoginModule
import com.dc.melodiasmario.feature.playlist.di.PlaylistModule
import com.dc.melodiasmario.feature.playlisttrack.di.PlaylistTrackModule
import com.dc.melodiasmario.feature.profile.di.ProfileModule
import com.dc.melodiasmario.feature.queue.di.QueueModule
import com.dc.melodiasmario.feature.removesong.di.RemoveSongModule
import com.dc.melodiasmario.feature.serversettings.di.ServerSettingsModule
import com.dc.melodiasmario.feature.settings.di.SettingsModule
import org.koin.core.annotation.ComponentScan
import org.koin.core.annotation.Module

/**
 * Registers shared dependencies with Koin.
 */
@Module(
    includes = [
        CoreModule::class,
        PlaylistTrackModule::class,
        CurrentTrackModule::class,
        AudioEffectModule::class,
        DiscoveryModule::class,
        ServerSettingsModule::class,
        LoginModule::class,
        GuildModule::class,
        PlaylistModule::class,
        ProfileModule::class,
        QueueModule::class,
        RemoveSongModule::class,
        SettingsModule::class

    ]
)
@ComponentScan("com.dc.melodiasmario.shared")
class SharedModule
