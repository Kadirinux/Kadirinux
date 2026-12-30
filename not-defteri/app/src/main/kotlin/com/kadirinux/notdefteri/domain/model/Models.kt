package com.kadirinux.notdefteri.domain.model

import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.text.RichText

/** Not ve etiket renkleri. Gerçek renk değerleri tema dosyasındadır; burada yalnızca anlam tutulur. */
enum class NoteColor { NONE, GREEN, BLUE, GOLD, ORANGE, RED, PURPLE }

data class Folder(val id: Long, val name: String)

data class Tag(val id: Long, val name: String, val color: NoteColor)

enum class AttachmentKind { IMAGE, AUDIO, DRAWING, FILE }

data class Attachment(
    val id: Long,
    val noteId: Long,
    val kind: AttachmentKind,
    /** Şifreli dosyanın uygulama içi adı. */
    val storedName: String,
    val displayName: String,
    val mimeType: String,
    val sizeBytes: Long,
    val durationMs: Long = 0,
    val transcript: Transcript? = null,
)

data class GeoPoint(val latitude: Double, val longitude: Double)

data class Note(
    val id: Long,
    val title: String,
    val body: RichText,
    val folderId: Long?,
    val color: NoteColor,
    val isPinned: Boolean,
    val isLocked: Boolean,
    val createdAt: Long,
    val updatedAt: Long,
    val trashedAt: Long?,
    val location: GeoPoint?,
    val tags: List<Tag>,
    val attachments: List<Attachment>,
)

data class Reminder(
    val id: Long,
    val noteId: Long?,
    val title: String,
    val at: Long,
    val isDone: Boolean,
)
