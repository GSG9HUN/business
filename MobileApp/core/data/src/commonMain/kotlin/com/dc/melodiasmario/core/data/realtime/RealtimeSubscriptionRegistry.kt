package com.dc.melodiasmario.core.data.realtime

import kotlin.collections.toSet

/**
 * Tracks active subscriptions and selects the required connection.
 *
 * Access must be serialized by the owning coordinator.
 */
internal class RealtimeSubscriptionRegistry {

    private val subscriptions = mutableListOf<RealtimeSubscription>()

    fun register(subscription: RealtimeSubscription) {
        subscriptions.add(subscription)
    }

    fun unregister(subscription: RealtimeSubscription) {
        subscriptions.remove(subscription)
    }

    fun removeExpired(generation: Long) {
        val expiredSubscriptions = subscriptions.filter { it.target.generation != generation }

        subscriptions.removeAll(elements = expiredSubscriptions.toSet())

        expiredSubscriptions.forEach { subscription -> subscription.close() }
    }

    fun resolveTarget(): RealtimeTarget? {
        val guildSubscription = subscriptions.lastOrNull { it.target.guildId != null }

        return guildSubscription?.target ?: subscriptions.lastOrNull()?.target
    }

    fun clear() {
        subscriptions.forEach { subscription -> subscription.close() }

        subscriptions.clear()
    }
}
