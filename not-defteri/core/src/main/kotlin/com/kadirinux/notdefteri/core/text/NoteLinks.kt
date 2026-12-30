package com.kadirinux.notdefteri.core.text

/** [[Not başlığı]] biçimindeki bağlantıları bulur. */
object NoteLinks {
    private val LINK = Regex("\\[\\[([^\\[\\]\\n]{1,200})\\]\\]")

    data class Link(val title: String, val range: IntRange)

    fun find(text: String): List<Link> =
        LINK.findAll(text).map { Link(it.groupValues[1].trim(), it.range) }.filter { it.title.isNotEmpty() }.toList()

    fun titles(text: String): Set<String> = find(text).map { it.title.folded() }.toSet()
}
