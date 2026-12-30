package com.kadirinux.notdefteri.domain.usecase

import com.kadirinux.notdefteri.core.text.folded
import com.kadirinux.notdefteri.domain.model.Note

/** Ana ekrandaki arama, klasör ve etiket süzgeci. */
data class NoteFilter(val query: String = "", val folderId: Long? = null, val tagId: Long? = null) {
    private val words: List<String> = query.folded().split(' ').map { it.removePrefix("#") }.filter(String::isNotBlank)

    fun apply(notes: List<Note>): List<Note> = notes.filter(::matches)

    fun matches(note: Note): Boolean {
        if (folderId != null && note.folderId != folderId) return false
        if (tagId != null && note.tags.none { it.id == tagId }) return false
        if (words.isEmpty()) return true
        val haystack = searchableText(note)
        return words.all(haystack::contains)
    }

    /** Kilitli notun yalnızca başlığı ve etiketleri aranır; içerik eşleşmesi bile bilgi sızdırırdı. */
    private fun searchableText(note: Note): String = buildString {
        append(note.title).append('\n')
        note.tags.forEach { append(it.name).append('\n') }
        if (!note.isLocked) {
            append(note.body.text).append('\n')
            note.attachments.forEach { append(it.displayName).append('\n').append(it.transcript?.plainText().orEmpty()).append('\n') }
        }
    }.folded()
}
