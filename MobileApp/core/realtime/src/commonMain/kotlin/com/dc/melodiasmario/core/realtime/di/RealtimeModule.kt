package com.dc.melodiasmario.core.realtime.di

import org.koin.core.annotation.ComponentScan
import org.koin.core.annotation.Module

/** Registers the stateless event sources used by screens and the playback monitor. */
@Module
@ComponentScan("com.dc.melodiasmario.core.realtime")
class RealtimeModule
