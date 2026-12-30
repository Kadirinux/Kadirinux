package com.kadirinux.notdefteri.data.repository

import androidx.room.withTransaction
import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.text.folded
import com.kadirinux.notdefteri.data.db.AppDatabase
import com.kadirinux.notdefteri.data.db.AttachmentEntity
import com.kadirinux.notdefteri.data.db.FolderEntity
import com.kadirinux.notdefteri.data.db.NoteTagEntity
import com.kadirinux.notdefteri.data.db.ReminderEntity
import com.kadirinux.notdefteri.data.db.TagEntity
import com.kadirinux.notdefteri.data.db.databaseJson
import com.kadirinux.notdefteri.data.db.toDomain
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.domain.model.Attachment
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.model.Folder
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.model.Reminder
import com.kadirinux.notdefteri.domain.model.Tag
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import com.kadirinux.notdefteri.domain.repository.FolderRepository
import com.kadirinux.notdefteri.domain.repository.ReminderRepository
import com.kadirinux.notdefteri.domain.repository.TagRepository
import com.kadirinux.notdefteri.reminder.AlarmScheduler
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.withContext
import javax.inject.Inject
import javax.inject.Singleton

@Singleton
class FolderRepositoryImpl @Inject constructor(database: AppDatabase) : FolderRepository {
    private val dao = database.folderDao()

    override fun observeAll(): Flow<List<Folder>> = dao.observeAll().map { folders -> folders.map { it.toDomain() } }

    override suspend fun getAll(): List<Folder> = dao.getAll().map { it.toDomain() }

    override suspend fun getOrCreate(name: String): Folder {
        val cleaned = name.trim()
        require(cleaned.isNotEmpty()) { "Klasör adı boş olamaz" }
        dao.insert(FolderEntity(name = cleaned, foldedName = cleaned.folded()))
        return checkNotNull(dao.findByName(cleaned.folded())).toDomain()
    }

    override suspend fun rename(id: Long, name: String) {
        val cleaned = name.trim()
        if (cleaned.isNotEmpty()) dao.rename(id, cleaned, cleaned.folded())
    }

    override suspend fun delete(id: Long) = dao.delete(id)
}

@Singleton
class TagRepositoryImpl @Inject constructor(private val database: AppDatabase) : TagRepository {
    private val dao = database.tagDao()

    override fun observeAll(): Flow<List<Tag>> = dao.observeAll().map { tags -> tags.map { it.toDomain() } }

    override suspend fun addToNote(noteId: Long, name: String): Tag = database.withTransaction {
        val cleaned = name.trim().removePrefix("#").trim()
        require(cleaned.isNotEmpty()) { "Etiket adı boş olamaz" }
        dao.insert(TagEntity(name = cleaned, foldedName = cleaned.folded(), color = NoteColor.NONE.name))
        val tag = checkNotNull(dao.findByName(cleaned.folded()))
        dao.link(NoteTagEntity(noteId, tag.id))
        tag.toDomain()
    }

    override suspend fun removeFromNote(noteId: Long, tagId: Long) = database.withTransaction {
        dao.unlink(noteId, tagId)
        dao.deleteUnused()
    }

    override suspend fun setColor(tagId: Long, color: NoteColor) = dao.setColor(tagId, color.name)

    override suspend fun delete(tagId: Long) = dao.delete(tagId)
}

@Singleton
class AttachmentRepositoryImpl @Inject constructor(
    database: AppDatabase,
    private val files: AttachmentStore,
) : AttachmentRepository {
    private val dao = database.attachmentDao()

    override fun observe(id: Long): Flow<Attachment?> = dao.observe(id).map { it?.toDomain() }

    override suspend fun get(id: Long): Attachment? = dao.get(id)?.toDomain()

    override suspend fun add(
        noteId: Long,
        kind: AttachmentKind,
        storedName: String,
        displayName: String,
        mimeType: String,
        durationMs: Long,
        transcript: Transcript?,
    ): Long = dao.insert(
        AttachmentEntity(
            noteId = noteId,
            kind = kind.name,
            storedName = storedName,
            displayName = displayName,
            mimeType = mimeType,
            sizeBytes = files.size(storedName),
            durationMs = durationMs,
            transcript = transcript?.let { databaseJson.encodeToString(Transcript.serializer(), it) },
        ),
    )

    override suspend fun setTranscript(id: Long, transcript: Transcript) =
        dao.setTranscript(id, databaseJson.encodeToString(Transcript.serializer(), transcript))

    override suspend fun delete(id: Long) {
        val attachment = dao.get(id) ?: return
        dao.delete(id)
        withContext(Dispatchers.IO) { files.delete(attachment.storedName) }
    }
}

@Singleton
class ReminderRepositoryImpl @Inject constructor(
    private val database: AppDatabase,
    private val alarms: AlarmScheduler,
) : ReminderRepository {
    private val dao = database.reminderDao()

    override fun observePending(): Flow<List<Reminder>> = dao.observePending().map { list -> list.map { it.toDomain() } }

    override fun observeForNote(noteId: Long): Flow<List<Reminder>> =
        dao.observeForNote(noteId).map { list -> list.map { it.toDomain() } }

    override suspend fun create(noteId: Long?, title: String, at: Long): Reminder {
        val entity = ReminderEntity(noteId = noteId, title = title, at = at, isDone = false)
        val reminder = entity.copy(id = dao.insert(entity)).toDomain()
        alarms.schedule(reminder)
        return reminder
    }

    override suspend fun complete(id: Long) {
        alarms.cancel(id)
        dao.complete(id)
    }

    override suspend fun delete(id: Long) {
        alarms.cancel(id)
        dao.delete(id)
    }

    override suspend fun rescheduleAll() = dao.getPending().forEach { reminder ->
        val isNoteTrashed = reminder.noteId?.let { database.noteDao().get(it)?.note?.trashedAt } != null
        if (!isNoteTrashed) alarms.schedule(reminder.toDomain())
    }
}
