package com.kadirinux.notdefteri

import androidx.test.ext.junit.runners.AndroidJUnit4
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.usecase.NoteFilter
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.runBlocking
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertThrows
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import java.io.ByteArrayInputStream
import java.io.ByteArrayOutputStream

@RunWith(AndroidJUnit4::class)
class DataLayerTest {
    private val environment = TestEnvironment()
    private val notes = environment.notes

    @After fun close() = environment.close()

    private suspend fun storedBody(id: Long): String = checkNotNull(environment.database.noteDao().get(id)).note.body

    private fun fileOf(text: String): String = environment.files.save(ByteArrayInputStream(text.toByteArray()))

    @Test fun should_saveAndReadNote() = runBlocking<Unit> {
        val id = notes.create("Alışveriş", RichText("süt"))
        notes.setColor(id, NoteColor.GREEN)
        notes.updateContent(id, "Alışveriş listesi", RichText("süt\nekmek"))
        val note = checkNotNull(notes.get(id))
        assertEquals("Alışveriş listesi", note.title)
        assertEquals("süt\nekmek", note.body.text)
        assertEquals(NoteColor.GREEN, note.color)
    }

    @Test fun should_encryptBody_when_noteIsLocked_andDecryptWhenUnlocked() = runBlocking<Unit> {
        val id = notes.create("Banka", RichText("gizli içerik"))
        notes.setLocked(id, true)
        assertFalse(storedBody(id).contains("gizli"))
        notes.updateContent(id, "Banka", RichText("yeni gizli içerik"))
        assertFalse(storedBody(id).contains("gizli"))
        assertEquals("yeni gizli içerik", notes.get(id)?.body?.text)
        notes.unlockAll()
        assertTrue(storedBody(id).contains("yeni gizli içerik"))
        assertEquals(false, notes.get(id)?.isLocked)
    }

    @Test fun should_cancelReminder_when_noteIsTrashed_andRescheduleWhenRestored() = runBlocking<Unit> {
        val id = notes.create("Randevu")
        val reminder = environment.reminders.create(id, "Doktor", System.currentTimeMillis() + 60_000)
        assertTrue(reminder.id in environment.alarms.scheduled)
        notes.moveToTrash(id)
        assertTrue(environment.alarms.scheduled.isEmpty())
        assertTrue(notes.observeActive().first().isEmpty())
        environment.reminders.rescheduleAll()
        assertTrue(environment.alarms.scheduled.isEmpty())
        notes.restore(id)
        assertTrue(reminder.id in environment.alarms.scheduled)
        assertEquals(1, notes.observeActive().first().size)
    }

    @Test fun should_deleteFileAndUnusedTag_when_noteIsDeletedForever() = runBlocking<Unit> {
        val id = notes.create("Fotoğraf")
        environment.tags.addToNote(id, "tatil")
        val file = fileOf("resim")
        environment.attachments.add(id, AttachmentKind.IMAGE, file, "a.jpg", "image/jpeg")
        assertTrue(environment.files.size(file) > 0)
        notes.moveToTrash(id)
        notes.purgeTrash(olderThan = System.currentTimeMillis() + 1)
        assertNull(notes.get(id))
        assertEquals(0, environment.files.size(file))
        assertTrue(environment.tags.observeAll().first().isEmpty())
    }

    @Test fun should_reuseTagAndFolder_when_onlyCaseDiffers() = runBlocking<Unit> {
        val id = notes.create("Not")
        val first = environment.tags.addToNote(id, "İŞ")
        val second = environment.tags.addToNote(id, "#iş")
        assertEquals(first.id, second.id)
        assertEquals(1, notes.get(id)?.tags?.size)
        assertEquals(environment.folders.getOrCreate("Ev").id, environment.folders.getOrCreate("ev ").id)
    }

    @Test fun should_keepNotes_when_folderIsDeleted() = runBlocking<Unit> {
        val folder = environment.folders.getOrCreate("Okul")
        val id = notes.create("Ödev", folderId = folder.id)
        environment.folders.delete(folder.id)
        val note = checkNotNull(notes.get(id))
        assertNull(note.folderId)
    }

    @Test fun should_searchTitleContentAndTags_butNotLockedContent() = runBlocking<Unit> {
        val id = notes.create("Plan", RichText("Işık faturası"))
        environment.tags.addToNote(id, "ev")
        suspend fun found(query: String): Boolean = NoteFilter(query).matches(checkNotNull(notes.get(id)))
        assertTrue(found("ışık"))
        assertTrue(found("#ev plan"))
        assertFalse(found("su"))
        notes.setLocked(id, true)
        assertFalse(found("ışık"))
        assertTrue(found("plan"))
    }

    @Test fun should_restoreBackupOnAnotherDevice() = runBlocking<Unit> {
        val id = notes.create("Gezi", RichText("Kapadokya"), environment.folders.getOrCreate("Tatil").id)
        notes.setLocked(id, true)
        environment.tags.addToNote(id, "2027")
        environment.attachments.add(id, AttachmentKind.FILE, fileOf("bilet"), "bilet.txt", "text/plain")
        environment.reminders.create(id, "Bilet al", System.currentTimeMillis() + 3_600_000)
        val backup = ByteArrayOutputStream()
        assertEquals(1, environment.backups.write(backup, "uzun parola"))
        assertFalse(backup.toString(Charsets.ISO_8859_1.name()).contains("Kapadokya"))

        TestEnvironment(seed = 9).use { other ->
            assertEquals(1, other.backups.read(ByteArrayInputStream(backup.toByteArray()), "uzun parola"))
            val note = other.notes.getActive().single()
            assertEquals("Kapadokya", note.body.text)
            assertTrue(note.isLocked)
            assertEquals("2027", note.tags.single().name)
            assertEquals("Tatil", other.folders.getAll().single { it.id == note.folderId }.name)
            assertEquals("bilet", other.files.input(note.attachments.single().storedName).use { it.readBytes().decodeToString() })
            assertEquals("Bilet al", other.alarms.scheduled.values.single().title)
        }
    }

    @Test fun should_changeNothing_when_backupPasswordIsWrong() = runBlocking<Unit> {
        notes.create("Not", RichText("içerik"))
        val backup = ByteArrayOutputStream()
        environment.backups.write(backup, "uzun parola")
        TestEnvironment(seed = 9).use { other ->
            assertThrows(Exception::class.java) {
                runBlocking { other.backups.read(ByteArrayInputStream(backup.toByteArray()), "yanlış parola") }
            }
            assertTrue(other.notes.getActive().isEmpty())
        }
    }
}
