package com.dc.melodiasmario.feature.discovery.di

import org.koin.core.annotation.ComponentScan
import org.koin.core.annotation.Module

/** Registers discovery presentation dependencies without introducing a UI dependency. */
@Module
@ComponentScan(value = ["com.dc.melodiasmario.feature.discovery.presentation"])
class DiscoveryModule
