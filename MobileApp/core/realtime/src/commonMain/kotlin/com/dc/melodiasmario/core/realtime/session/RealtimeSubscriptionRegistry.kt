package com.dc.melodiasmario.core.realtime.session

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
        val expiredSubscriptions = subscriptions.filter { subscription -> subscription.target.generation != generation }

        subscriptions.removeAll(elements = expiredSubscriptions.toSet())

        expiredSubscriptions.forEach { subscription -> subscription.close() }
    }

    fun resolveTarget(): RealtimeTarget? {
        val guildSubscription = subscriptions.lastOrNull { subscription -> subscription.target.guildId != null }

        val selected = guildSubscription?.target ?: subscriptions.lastOrNull()?.target ?: return null
        val topics = subscriptions.asSequence()
            .map { subscription -> subscription.target }
            .filter { target ->
                target.generation == selected.generation
                    && (target.guildId == null || target.guildId == selected.guildId)
            }
            .flatMap { target -> target.topics }
            .toSet()

        return selected.copy(topics = topics)
    }

    fun clear() {
        subscriptions.forEach { subscription -> subscription.close() }

        subscriptions.clear()
    }
}
