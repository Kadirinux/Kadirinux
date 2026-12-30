package com.kadirinux.notdefteri.domain.repository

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
import kotlinx.coroutines.flow.Flow

interface NoteRepository {
    /** Çöpte olmayan notlar; sabitlenenler önce, sonra en son düzenlenen. */
    fun observeActive(): Flow<List<Note>>
    fun observeTrash(): Flow<List<Note>>
    fun observe(id: Long): Flow<Note?>
    suspend fun get(id: Long): Note?
    suspend fun getActive(): List<Note>
    suspend fun create(title: String = "", body: RichText = RichText(), folderId: Long? = null): Long
    suspend fun updateContent(id: Long, title: String, body: RichText)
    suspend fun setFolder(id: Long, folderId: Long?)
    suspend fun setColor(id: Long, color: NoteColor)
    suspend fun setPinned(id: Long, isPinned: Boolean)
    suspend fun setLocked(id: Long, isLocked: Boolean)
    /** PIN kaldırılırken kullanılır; çöptekiler dahil tüm not kilitlerini açar. */
    suspend fun unlockAll()
    suspend fun setLocation(id: Long, location: GeoPoint?)
    suspend fun moveToTrash(id: Long)
    suspend fun restore(id: Long)
    /** Notu, eklerini ve hatırlatıcılarını kalıcı olarak siler. */
    suspend fun deleteForever(id: Long)
    /** [olderThan] anından önce çöpe atılanları kalıcı olarak siler. */
    suspend fun purgeTrash(olderThan: Long)
}

interface FolderRepository {
    fun observeAll(): Flow<List<Folder>>
    suspend fun getAll(): List<Folder>
    /** Aynı adlı klasör varsa onu, yoksa yenisini döndürür. */
    suspend fun getOrCreate(name: String): Folder
    suspend fun rename(id: Long, name: String)
    /** Klasörü siler; içindeki notlar klasörsüz kalır, silinmez. */
    suspend fun delete(id: Long)
}

interface TagRepository {
    fun observeAll(): Flow<List<Tag>>
    suspend fun addToNote(noteId: Long, name: String): Tag
    suspend fun removeFromNote(noteId: Long, tagId: Long)
    suspend fun setColor(tagId: Long, color: NoteColor)
    suspend fun delete(tagId: Long)
}

interface AttachmentRepository {
    fun observe(id: Long): Flow<Attachment?>
    suspend fun get(id: Long): Attachment?
    suspend fun add(
        noteId: Long,
        kind: AttachmentKind,
        storedName: String,
        displayName: String,
        mimeType: String,
        durationMs: Long = 0,
        transcript: Transcript? = null,
    ): Long
    suspend fun setTranscript(id: Long, transcript: Transcript)
    suspend fun delete(id: Long)
}

interface ReminderRepository {
    fun observePending(): Flow<List<Reminder>>
    fun observeForNote(noteId: Long): Flow<List<Reminder>>
    suspend fun create(noteId: Long?, title: String, at: Long): Reminder
    suspend fun complete(id: Long)
    suspend fun delete(id: Long)
    /** Cihaz yeniden başlayınca silinen alarmları tekrar kurar. */
    suspend fun rescheduleAll()
}
