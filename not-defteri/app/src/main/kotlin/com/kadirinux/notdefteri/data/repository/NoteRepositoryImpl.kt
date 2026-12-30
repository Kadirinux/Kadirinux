package com.kadirinux.notdefteri.data.repository

import androidx.room.withTransaction
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.data.db.AppDatabase
import com.kadirinux.notdefteri.data.db.NoteEntity
import com.kadirinux.notdefteri.data.db.NoteWithDetails
import com.kadirinux.notdefteri.data.db.toDomain
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.data.security.NoteBodyCipher
import com.kadirinux.notdefteri.domain.model.GeoPoint
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.reminder.AlarmScheduler
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.withContext
import javax.inject.Inject
import javax.inject.Singleton

@Singleton
class NoteRepositoryImpl @Inject constructor(
    private val database: AppDatabase,
    private val bodyCipher: NoteBodyCipher,
    private val files: AttachmentStore,
    private val alarms: AlarmScheduler,
) : NoteRepository {
    private val dao = database.noteDao()

    override fun observeActive(): Flow<List<Note>> = dao.observeActive().toNotes()

    override fun observeTrash(): Flow<List<Note>> = dao.observeTrash().toNotes()

    override fun observe(id: Long): Flow<Note?> = dao.observe(id).map { it?.toNote() }.flowOn(Dispatchers.Default)

    override suspend fun get(id: Long): Note? = withContext(Dispatchers.Default) { dao.get(id)?.toNote() }

    override suspend fun getActive(): List<Note> = withContext(Dispatchers.Default) { dao.getActive().map { it.toNote() } }

    override suspend fun create(title: String, body: RichText, folderId: Long?): Long {
        val now = System.currentTimeMillis()
        return dao.insert(
            NoteEntity(
                title = title,
                body = bodyCipher.encode(body, isLocked = false),
                folderId = folderId,
                color = NoteColor.NONE.name,
                isPinned = false,
                isLocked = false,
                createdAt = now,
                updatedAt = now,
                trashedAt = null,
                latitude = null,
                longitude = null,
            ),
        )
    }

    // Kilit durumu ile gövde aynı işlemde okunup yazılır; araya giren kilitleme düz metin bırakamaz.
    override suspend fun updateContent(id: Long, title: String, body: RichText) = database.withTransaction {
        val current = dao.get(id)?.note ?: return@withTransaction
        dao.updateContent(id, title, bodyCipher.encode(body, current.isLocked), System.currentTimeMillis())
    }

    override suspend fun setLocked(id: Long, isLocked: Boolean) = database.withTransaction {
        val current = dao.get(id)?.note ?: return@withTransaction
        if (current.isLocked == isLocked) return@withTransaction
        val body = bodyCipher.decode(current.body, current.isLocked)
        dao.updateLock(id, bodyCipher.encode(body, isLocked), isLocked)
    }

    override suspend fun unlockAll() = database.withTransaction { dao.lockedIds().forEach { setLocked(it, false) } }

    override suspend fun setFolder(id: Long, folderId: Long?) = dao.setFolder(id, folderId)

    override suspend fun setColor(id: Long, color: NoteColor) = dao.setColor(id, color.name)

    override suspend fun setPinned(id: Long, isPinned: Boolean) = dao.setPinned(id, isPinned)

    override suspend fun setLocation(id: Long, location: GeoPoint?) =
        dao.setLocation(id, location?.latitude, location?.longitude)

    override suspend fun moveToTrash(id: Long) {
        // Çöpteki notun hatırlatıcısı çalmamalı; geri yüklenince yeniden kurulur.
        database.reminderDao().getForNote(id).forEach { alarms.cancel(it.id) }
        dao.setTrashedAt(id, System.currentTimeMillis())
    }

    override suspend fun restore(id: Long) {
        dao.setTrashedAt(id, null)
        database.reminderDao().getForNote(id).forEach { alarms.schedule(it.toDomain()) }
    }

    override suspend fun deleteForever(id: Long) {
        val note = dao.get(id) ?: return
        database.reminderDao().getForNote(id).forEach { alarms.cancel(it.id) }
        dao.delete(id)
        database.tagDao().deleteUnused()
        withContext(Dispatchers.IO) { note.attachments.forEach { files.delete(it.storedName) } }
    }

    override suspend fun purgeTrash(olderThan: Long) = dao.trashedBefore(olderThan).forEach { deleteForever(it) }

    private fun Flow<List<NoteWithDetails>>.toNotes(): Flow<List<Note>> =
        map { notes -> notes.map { it.toNote() } }.flowOn(Dispatchers.Default)

    private fun NoteWithDetails.toNote(): Note = toDomain(bodyCipher.decode(note.body, note.isLocked))
}
