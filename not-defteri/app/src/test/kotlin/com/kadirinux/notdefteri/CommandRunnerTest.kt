package com.kadirinux.notdefteri

import androidx.test.ext.junit.runners.AndroidJUnit4
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.domain.usecase.CommandPlan
import com.kadirinux.notdefteri.domain.usecase.ExecutedCommand
import kotlinx.coroutines.runBlocking
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith

@RunWith(AndroidJUnit4::class)
class CommandRunnerTest {
    private val environment = TestEnvironment()
    private val notes = environment.notes
    private val commands = environment.commands

    @After fun close() = environment.close()

    private suspend fun run(input: String, currentNoteId: Long? = null): ExecutedCommand {
        val plan = commands.plan(input, currentNoteId) as CommandPlan.Ready
        return commands.execute(plan.command, plan.candidates.firstOrNull())
    }

    @Test fun should_createNoteInFolder_andUndo() = runBlocking<Unit> {
        val executed = run("İş klasöründe toplantı diye bir not oluştur")
        val note = notes.getActive().single()
        assertEquals("Toplantı", note.title)
        assertEquals("İş", environment.folders.getAll().single { it.id == note.folderId }.name)
        executed.undo()
        assertTrue(notes.getActive().isEmpty())
    }

    @Test fun should_askConfirmation_beforeDelete_andUndo() = runBlocking<Unit> {
        notes.create("Alışveriş listesi")
        val plan = commands.plan("alışveriş notunu sil", null) as CommandPlan.Ready
        assertTrue(plan.needsConfirmation)
        assertEquals(1, notes.getActive().size)
        val executed = commands.execute(plan.command, plan.candidates.single())
        assertTrue(notes.getActive().isEmpty())
        executed.undo()
        assertEquals("Alışveriş listesi", notes.getActive().single().title)
    }

    @Test fun should_offerChoice_when_severalNotesMatch() = runBlocking<Unit> {
        notes.create("Toplantı")
        notes.create("Toplantı")
        val plan = commands.plan("toplantı notunu sil", null) as CommandPlan.Ready
        assertEquals(2, plan.candidates.size)
    }

    @Test fun should_appendItemWithListStyle_andUndo() = runBlocking<Unit> {
        val id = notes.create("Alışveriş", RichText(RichText.CHECKED + "süt"))
        val executed = run("alışveriş notuna ekmek ekle")
        assertEquals("${RichText.CHECKED}süt\n${RichText.UNCHECKED}ekmek", notes.get(id)?.body?.text)
        executed.undo()
        assertEquals("${RichText.CHECKED}süt", notes.get(id)?.body?.text)
    }

    @Test fun should_notEditLockedNote() = runBlocking<Unit> {
        val id = notes.create("Günlük", RichText("özel"))
        notes.setLocked(id, true)
        assertTrue(commands.plan("günlük notuna deneme ekle", null) is CommandPlan.NoteIsLocked)
    }

    @Test fun should_applyToOpenNote_when_userSaysThisNote() = runBlocking<Unit> {
        val id = notes.create("Açık not")
        notes.create("Başka not")
        run("bu notu sabitle", currentNoteId = id)
        assertEquals(true, notes.get(id)?.isPinned)
        run("bu nota acil etiketi ekle", currentNoteId = id).undo()
        assertFalse(checkNotNull(notes.get(id)).tags.any())
    }

    @Test fun should_createReminder_andUndo() = runBlocking<Unit> {
        val executed = run("yarın saat 9'da annemi aramayı hatırlat")
        assertEquals("Annemi arama", environment.alarms.scheduled.values.single().title)
        executed.undo()
        assertTrue(environment.alarms.scheduled.isEmpty())
        assertNull(executed.noteId)
    }

    @Test fun should_reportUnknownCommandAndMissingNote() = runBlocking<Unit> {
        assertEquals(CommandPlan.NotUnderstood, commands.plan("hava çok güzel", null))
        assertEquals(CommandPlan.NoteNotFound("futbol"), commands.plan("futbol notunu sil", null))
        assertEquals(CommandPlan.Search("bütçe"), commands.plan("bütçe notlarını bul", null))
    }
}
