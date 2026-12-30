package com.kadirinux.notdefteri.export

import android.content.Context
import android.net.Uri
import androidx.room.withTransaction
import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.security.BackupCrypto
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.data.db.AppDatabase
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.model.GeoPoint
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import com.kadirinux.notdefteri.domain.repository.FolderRepository
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.domain.repository.ReminderRepository
import com.kadirinux.notdefteri.domain.repository.TagRepository
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.withContext
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import java.io.IOException
import java.io.InputStream
import java.io.OutputStream
import java.util.zip.ZipEntry
import java.util.zip.ZipInputStream
import java.util.zip.ZipOutputStream
import javax.inject.Inject

@Serializable
internal data class BackupContent(val version: Int, val notes: List<BackupNote>)

@Serializable
internal data class BackupNote(
    val title: String,
    val body: RichText,
    val folder: String? = null,
    val color: String,
    val isPinned: Boolean,
    val isLocked: Boolean,
    val latitude: Double? = null,
    val longitude: Double? = null,
    val tags: List<BackupTag> = emptyList(),
    val attachments: List<BackupAttachment> = emptyList(),
    val reminders: List<BackupReminder> = emptyList(),
)

@Serializable
internal data class BackupTag(val name: String, val color: String)

@Serializable
internal data class BackupReminder(val title: String, val at: Long)

@Serializable
internal data class BackupAttachment(
    val file: String,
    val kind: String,
    val displayName: String,
    val mimeType: String,
    val durationMs: Long,
    val transcript: Transcript? = null,
)

/**
 * Tüm notları tek bir parola korumalı dosyaya yazar. Cihaz anahtarları Keystore'dan çıkarılamadığı için
 * içerik önce çözülür, sonra parolayla yeniden şifrelenir; böylece yedek başka cihazda da açılabilir.
 */
class BackupManager @Inject constructor(
    @param:ApplicationContext private val context: Context,
    private val database: AppDatabase,
    private val notes: NoteRepository,
    private val folders: FolderRepository,
    private val tags: TagRepository,
    private val attachments: AttachmentRepository,
    private val reminders: ReminderRepository,
    private val files: AttachmentStore,
) {
    private val json = Json { ignoreUnknownKeys = true }

    /** @return yedeklenen not sayısı. */
    suspend fun backup(target: Uri, password: String): Int = withContext(Dispatchers.IO) {
        val output = context.contentResolver.openOutputStream(target, "wt") ?: throw IOException("Dosya açılamadı")
        output.buffered().use { write(it, password) }
    }

    /** Yedekteki notları mevcutların yanına ekler; hiçbir notun üzerine yazmaz. */
    suspend fun restore(source: Uri, password: String): Int = withContext(Dispatchers.IO) {
        val input = context.contentResolver.openInputStream(source) ?: throw IOException("Dosya açılamadı")
        input.buffered().use { read(it, password) }
    }

    internal suspend fun write(output: OutputStream, password: String): Int {
        val content = snapshot()
        ZipOutputStream(BackupCrypto.encryptingStream(output, password)).use { zip ->
            // Ses ve görsel zaten sıkışık ya da büyüktür; hızlı düzey yeterlidir.
            zip.setLevel(1)
            for (attachment in content.notes.flatMap { it.attachments }) {
                zip.putNextEntry(ZipEntry(FILE_PREFIX + attachment.file))
                files.input(attachment.file).use { it.copyTo(zip) }
                zip.closeEntry()
            }
            // İçerik en sona yazılır: okurken bulunması dosyanın eksik olmadığını da gösterir.
            zip.putNextEntry(ZipEntry(CONTENT_ENTRY))
            zip.write(json.encodeToString(BackupContent.serializer(), content).toByteArray())
            zip.closeEntry()
        }
        return content.notes.size
    }

    internal suspend fun read(input: InputStream, password: String): Int {
        val restoredFiles = mutableMapOf<String, String>()
        try {
            var content: BackupContent? = null
            ZipInputStream(BackupCrypto.decryptingStream(input, password)).use { zip ->
                while (true) {
                    val entry = zip.nextEntry ?: break
                    if (entry.name == CONTENT_ENTRY) {
                        content = json.decodeFromString(BackupContent.serializer(), zip.readBytes().decodeToString())
                    } else if (entry.name.startsWith(FILE_PREFIX)) {
                        restoredFiles[entry.name.removePrefix(FILE_PREFIX)] = files.save(zip)
                    }
                }
            }
            val complete = content ?: throw IOException("Yedek dosyası eksik")
            if (complete.version > VERSION) throw IOException("Yedek daha yeni bir sürümle alınmış")
            database.withTransaction { complete.notes.forEach { insert(it, restoredFiles) } }
            return complete.notes.size
        } catch (error: Exception) {
            restoredFiles.values.forEach(files::delete)
            throw error
        }
    }

    private suspend fun snapshot(): BackupContent {
        val folderNames = folders.getAll().associate { it.id to it.name }
        return BackupContent(
            VERSION,
            notes.getActive().map { note ->
                BackupNote(
                    title = note.title,
                    body = note.body,
                    folder = note.folderId?.let(folderNames::get),
                    color = note.color.name,
                    isPinned = note.isPinned,
                    isLocked = note.isLocked,
                    latitude = note.location?.latitude,
                    longitude = note.location?.longitude,
                    tags = note.tags.map { BackupTag(it.name, it.color.name) },
                    attachments = note.attachments.map {
                        BackupAttachment(it.storedName, it.kind.name, it.displayName, it.mimeType, it.durationMs, it.transcript)
                    },
                    reminders = reminders.observeForNote(note.id).first().map { BackupReminder(it.title, it.at) },
                )
            },
        )
    }

    private suspend fun insert(note: BackupNote, restoredFiles: Map<String, String>) {
        val folderId = note.folder?.let { folders.getOrCreate(it).id }
        val id = notes.create(note.title, note.body, folderId)
        notes.setColor(id, parseColor(note.color))
        notes.setPinned(id, note.isPinned)
        if (note.latitude != null && note.longitude != null) notes.setLocation(id, GeoPoint(note.latitude, note.longitude))
        for (tag in note.tags) {
            val saved = tags.addToNote(id, tag.name)
            if (saved.color == NoteColor.NONE) tags.setColor(saved.id, parseColor(tag.color))
        }
        for (attachment in note.attachments) {
            val storedName = restoredFiles[attachment.file] ?: throw IOException("Yedekte ek dosyası eksik")
            attachments.add(
                id, AttachmentKind.valueOf(attachment.kind), storedName, attachment.displayName,
                attachment.mimeType, attachment.durationMs, attachment.transcript,
            )
        }
        val now = System.currentTimeMillis()
        note.reminders.filter { it.at > now }.forEach { reminders.create(id, it.title, it.at) }
        if (note.isLocked) notes.setLocked(id, true)
    }

    private fun parseColor(name: String): NoteColor = NoteColor.entries.firstOrNull { it.name == name } ?: NoteColor.NONE

    private companion object {
        const val VERSION = 1
        const val CONTENT_ENTRY = "content.json"
        const val FILE_PREFIX = "files/"
    }
}
