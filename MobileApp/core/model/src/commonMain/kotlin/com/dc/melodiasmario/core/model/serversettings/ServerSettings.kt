package com.dc.melodiasmario.core.model.serversettings

/**
 * Confirmed guild preferences and fresh management rights; Discord identifiers remain strings.
 * @property guildName Fresh Discord guild name.
 * @property canManage Whether current permissions allow preference edits.
 * @property persistent Whether the bot remains connected without music.
 * @property autoplay Whether recommendations continue an empty queue.
 * @property voteSkip Whether ordinary skips require listener votes.
 * @property djRoleId Role allowed to bypass voting, or null when unset.
 * @property roles Current guild roles excluding everyone.
 */
data class ServerSettings(
    val guildName: String = "",
    val canManage: Boolean = false,
    val persistent: Boolean = false,
    val autoplay: Boolean = false,
    val voteSkip: Boolean = false,
    val djRoleId: String? = null,
    val roles: List<ServerRole> = emptyList()
)
