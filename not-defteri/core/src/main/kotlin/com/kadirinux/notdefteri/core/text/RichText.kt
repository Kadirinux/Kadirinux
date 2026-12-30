package com.kadirinux.notdefteri.core.text

import kotlinx.serialization.Serializable

@Serializable
enum class RichStyle { BOLD, ITALIC, HEADING }

/** [start, end) aralığına uygulanan biçim. */
@Serializable
data class RichSpan(val start: Int, val end: Int, val style: RichStyle)

/**
 * Notun biçimli gövdesi. Madde ve onay kutuları metnin içinde satır öneki olarak durur; bu sayede
 * arama, kopyalama ve klavye davranışı ek bir belge ağacı gerektirmeden doğal çalışır.
 */
@Serializable
data class RichText(val text: String = "", val spans: List<RichSpan> = emptyList()) {
    val isBlank: Boolean get() = text.isBlank()

    fun hasStyle(style: RichStyle, start: Int, end: Int): Boolean {
        if (text.isEmpty()) return false
        if (start == end) {
            val index = (start - 1).coerceAtLeast(0)
            return spans.any { it.style == style && index >= it.start && index < it.end }
        }
        return spans.any { it.style == style && it.start <= start && it.end >= end }
    }

    companion object {
        const val BULLET = "• "
        const val UNCHECKED = "☐ "
        const val CHECKED = "☑ "
        val LINE_PREFIXES: List<String> = listOf(BULLET, UNCHECKED, CHECKED)
    }
}

data class ChecklistProgress(val done: Int, val total: Int)

fun RichText.checklistProgress(): ChecklistProgress {
    val lines = text.lines()
    val done = lines.count { it.startsWith(RichText.CHECKED) }
    return ChecklistProgress(done, done + lines.count { it.startsWith(RichText.UNCHECKED) })
}
