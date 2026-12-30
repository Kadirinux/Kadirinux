package com.kadirinux.notdefteri.data.db

import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.domain.model.Attachment
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.model.Folder
import com.kadirinux.notdefteri.domain.model.GeoPoint
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.model.Reminder
import com.kadirinux.notdefteri.domain.model.Tag
import kotlinx.serialization.json.Json

internal val databaseJson = Json { ignoreUnknownKeys = true }

private fun parseColor(name: String): NoteColor = NoteColor.entries.firstOrNull { it.name == name } ?: NoteColor.NONE

fun NoteWithDetails.toDomain(body: RichText): Note = Note(
    id = note.id,
    title = note.title,
    body = body,
    folderId = note.folderId,
    color = parseColor(note.color),
    isPinned = note.isPinned,
    isLocked = note.isLocked,
    createdAt = note.createdAt,
    updatedAt = note.updatedAt,
    trashedAt = note.trashedAt,
    location = if (note.latitude != null && note.longitude != null) GeoPoint(note.latitude, note.longitude) else null,
    tags = tags.map(TagEntity::toDomain).sortedBy { it.name },
    attachments = attachments.map(AttachmentEntity::toDomain).sortedBy { it.id },
)

fun TagEntity.toDomain() = Tag(id, name, parseColor(color))

fun FolderEntity.toDomain() = Folder(id, name)

fun ReminderEntity.toDomain() = Reminder(id, noteId, title, at, isDone)

fun AttachmentEntity.toDomain() = Attachment(
    id = id,
    noteId = noteId,
    kind = AttachmentKind.valueOf(kind),
    storedName = storedName,
    displayName = displayName,
    mimeType = mimeType,
    sizeBytes = sizeBytes,
    durationMs = durationMs,
    transcript = transcript?.let { databaseJson.decodeFromString<Transcript>(it) },
)
