package com.kadirinux.notdefteri.data.db

import androidx.room.Dao
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.Query
import androidx.room.Transaction
import kotlinx.coroutines.flow.Flow

@Dao
interface NoteDao {
    @Transaction
    @Query("SELECT * FROM notes WHERE trashedAt IS NULL ORDER BY isPinned DESC, updatedAt DESC")
    fun observeActive(): Flow<List<NoteWithDetails>>

    @Transaction
    @Query("SELECT * FROM notes WHERE trashedAt IS NULL ORDER BY isPinned DESC, updatedAt DESC")
    suspend fun getActive(): List<NoteWithDetails>

    @Transaction
    @Query("SELECT * FROM notes WHERE trashedAt IS NOT NULL ORDER BY trashedAt DESC")
    fun observeTrash(): Flow<List<NoteWithDetails>>

    @Transaction
    @Query("SELECT * FROM notes WHERE id = :id")
    fun observe(id: Long): Flow<NoteWithDetails?>

    @Transaction
    @Query("SELECT * FROM notes WHERE id = :id")
    suspend fun get(id: Long): NoteWithDetails?

    @Insert
    suspend fun insert(note: NoteEntity): Long

    @Query("UPDATE notes SET title = :title, body = :body, updatedAt = :now WHERE id = :id")
    suspend fun updateContent(id: Long, title: String, body: String, now: Long)

    @Query("UPDATE notes SET body = :body, isLocked = :isLocked WHERE id = :id")
    suspend fun updateLock(id: Long, body: String, isLocked: Boolean)

    @Query("UPDATE notes SET folderId = :folderId WHERE id = :id")
    suspend fun setFolder(id: Long, folderId: Long?)

    @Query("UPDATE notes SET color = :color WHERE id = :id")
    suspend fun setColor(id: Long, color: String)

    @Query("UPDATE notes SET isPinned = :isPinned WHERE id = :id")
    suspend fun setPinned(id: Long, isPinned: Boolean)

    @Query("UPDATE notes SET latitude = :latitude, longitude = :longitude WHERE id = :id")
    suspend fun setLocation(id: Long, latitude: Double?, longitude: Double?)

    @Query("UPDATE notes SET trashedAt = :trashedAt WHERE id = :id")
    suspend fun setTrashedAt(id: Long, trashedAt: Long?)

    @Query("DELETE FROM notes WHERE id = :id")
    suspend fun delete(id: Long)

    @Query("SELECT id FROM notes WHERE trashedAt IS NOT NULL AND trashedAt < :before")
    suspend fun trashedBefore(before: Long): List<Long>

    @Query("SELECT id FROM notes WHERE isLocked = 1")
    suspend fun lockedIds(): List<Long>
}

@Dao
interface FolderDao {
    @Query("SELECT * FROM folders ORDER BY foldedName")
    fun observeAll(): Flow<List<FolderEntity>>

    @Query("SELECT * FROM folders ORDER BY foldedName")
    suspend fun getAll(): List<FolderEntity>

    @Query("SELECT * FROM folders WHERE foldedName = :foldedName")
    suspend fun findByName(foldedName: String): FolderEntity?

    @Insert(onConflict = OnConflictStrategy.IGNORE)
    suspend fun insert(folder: FolderEntity): Long

    @Query("UPDATE OR IGNORE folders SET name = :name, foldedName = :foldedName WHERE id = :id")
    suspend fun rename(id: Long, name: String, foldedName: String)

    @Query("DELETE FROM folders WHERE id = :id")
    suspend fun delete(id: Long)
}

@Dao
interface TagDao {
    @Query("SELECT * FROM tags ORDER BY foldedName")
    fun observeAll(): Flow<List<TagEntity>>

    @Query("SELECT * FROM tags WHERE foldedName = :foldedName")
    suspend fun findByName(foldedName: String): TagEntity?

    @Insert(onConflict = OnConflictStrategy.IGNORE)
    suspend fun insert(tag: TagEntity): Long

    @Insert(onConflict = OnConflictStrategy.IGNORE)
    suspend fun link(noteTag: NoteTagEntity)

    @Query("DELETE FROM note_tags WHERE noteId = :noteId AND tagId = :tagId")
    suspend fun unlink(noteId: Long, tagId: Long)

    @Query("DELETE FROM tags WHERE id NOT IN (SELECT tagId FROM note_tags)")
    suspend fun deleteUnused()

    @Query("UPDATE tags SET color = :color WHERE id = :id")
    suspend fun setColor(id: Long, color: String)

    @Query("DELETE FROM tags WHERE id = :id")
    suspend fun delete(id: Long)
}

@Dao
interface AttachmentDao {
    @Query("SELECT * FROM attachments WHERE id = :id")
    fun observe(id: Long): Flow<AttachmentEntity?>

    @Query("SELECT * FROM attachments WHERE id = :id")
    suspend fun get(id: Long): AttachmentEntity?

    @Query("SELECT storedName FROM attachments")
    suspend fun allStoredNames(): List<String>

    @Insert
    suspend fun insert(attachment: AttachmentEntity): Long

    @Query("UPDATE attachments SET transcript = :transcript WHERE id = :id")
    suspend fun setTranscript(id: Long, transcript: String)

    @Query("DELETE FROM attachments WHERE id = :id")
    suspend fun delete(id: Long)
}

@Dao
interface ReminderDao {
    @Query("SELECT * FROM reminders WHERE isDone = 0 ORDER BY at")
    fun observePending(): Flow<List<ReminderEntity>>

    @Query("SELECT * FROM reminders WHERE isDone = 0 ORDER BY at")
    suspend fun getPending(): List<ReminderEntity>

    @Query("SELECT * FROM reminders WHERE noteId = :noteId AND isDone = 0 ORDER BY at")
    fun observeForNote(noteId: Long): Flow<List<ReminderEntity>>

    @Query("SELECT * FROM reminders WHERE noteId = :noteId AND isDone = 0")
    suspend fun getForNote(noteId: Long): List<ReminderEntity>

    @Insert
    suspend fun insert(reminder: ReminderEntity): Long

    @Query("UPDATE reminders SET isDone = 1 WHERE id = :id")
    suspend fun complete(id: Long)

    @Query("DELETE FROM reminders WHERE id = :id")
    suspend fun delete(id: Long)
}
