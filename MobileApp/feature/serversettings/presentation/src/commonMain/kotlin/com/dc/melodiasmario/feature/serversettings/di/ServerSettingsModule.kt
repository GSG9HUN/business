package com.dc.melodiasmario.feature.serversettings.di

import org.koin.core.annotation.ComponentScan
import org.koin.core.annotation.Module

/** Registers the independent server settings presentation feature. */
@Module
@ComponentScan(value = ["com.dc.melodiasmario.feature.serversettings.presentation"])
class ServerSettingsModule
