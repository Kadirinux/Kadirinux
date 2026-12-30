package com.kadirinux.notdefteri.core.export

import com.kadirinux.notdefteri.core.text.MarkdownCodec
import com.kadirinux.notdefteri.core.text.RichText
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json

/** Dışa aktarılan notun taşınabilir biçimi. */
@Serializable
data class ExportedNote(
    val title: String,
    val body: RichText,
    val folder: String? = null,
    val tags: List<String> = emptyList(),
    val createdAt: String,
    val updatedAt: String,
    val transcripts: List<String> = emptyList(),
)

object NoteExporter {
    private val json = Json { prettyPrint = true }

    fun toJson(note: ExportedNote): String = json.encodeToString(ExportedNote.serializer(), note)

    fun toMarkdown(note: ExportedNote): String = buildString {
        if (note.title.isNotBlank()) append("# ").append(note.title).append("\n\n")
        if (note.tags.isNotEmpty()) append(note.tags.joinToString(" ") { "#" + it.replace(' ', '-') }).append("\n\n")
        append(MarkdownCodec.encode(note.body))
        note.transcripts.forEach { append("\n\n---\n\n").append(it) }
        append('\n')
    }

    fun toPlainText(note: ExportedNote): String = buildString {
        if (note.title.isNotBlank()) append(note.title).append("\n\n")
        append(note.body.text)
        note.transcripts.forEach { append("\n\n").append(it) }
        append('\n')
    }

    /** Başlıktan güvenli bir dosya adı üretir. */
    fun fileName(title: String, extension: String): String {
        val safe = title.trim().replace(Regex("[\\\\/:*?\"<>|\\p{Cc}]+"), " ").trim(' ', '.').take(60)
        return "${safe.ifEmpty { "not" }}.$extension"
    }
}
