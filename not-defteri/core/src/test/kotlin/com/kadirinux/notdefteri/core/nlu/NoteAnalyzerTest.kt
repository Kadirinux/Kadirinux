package com.kadirinux.notdefteri.core.nlu

import com.kadirinux.notdefteri.core.text.RichText
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import java.time.LocalDateTime

class NoteAnalyzerTest {
    private val now = LocalDateTime.of(2026, 12, 30, 10, 15)
    private fun analyze(text: String, title: String = "", tags: Set<String> = emptySet()) =
        NoteAnalyzer.analyze(title, RichText(text), now, tags)

    private inline fun <reified T> List<NoteSuggestion>.only(): List<T> = filterIsInstance<T>()

    @Test fun should_suggestReminder_when_noteMentionsAppointment() {
        val reminder = analyze("bugün 4'te randevum var").only<NoteSuggestion.Reminder>().single()
        assertEquals(LocalDateTime.of(2026, 12, 30, 16, 0), reminder.at)
        assertEquals("Randevum var", reminder.title)
        assertTrue(reminder.hasTime)
    }

    @Test fun should_suggestReminder_when_onlyTitleHasTime() {
        val reminder = analyze("notlar", title = "Yarın 14:00 doktor").only<NoteSuggestion.Reminder>().single()
        assertEquals("Doktor", reminder.title)
    }

    @Test fun should_notSuggestReminder_when_eventIsPastOrDone() {
        assertTrue(analyze("dün 4'te randevum vardı").only<NoteSuggestion.Reminder>().isEmpty())
        assertTrue(analyze("bugün 09:00'da toplantı yaptık").only<NoteSuggestion.Reminder>().isEmpty())
        assertTrue(analyze("☑ yarın 4'te randevu").only<NoteSuggestion.Reminder>().isEmpty())
    }

    @Test fun should_requireEventOrTask_when_timeIsMissing() {
        assertTrue(analyze("yarın hava güzel olacak").only<NoteSuggestion.Reminder>().isEmpty())
        assertEquals(1, analyze("yarın fatura ödenecek").only<NoteSuggestion.Reminder>().size)
    }

    @Test fun should_suggestChecklist_when_linesLookLikeTasks() {
        val checklist = analyze("Süt al\nFaturayı öde\nHava güzeldi").only<NoteSuggestion.Checklist>().single()
        assertEquals(listOf("Süt al", "Faturayı öde"), checklist.lines)
    }

    @Test fun should_findPeople_when_nameHasCue() {
        assertEquals(listOf("Ahmet"), analyze("Ahmet Bey raporu istedi").only<NoteSuggestion.Person>().map { it.name })
        assertEquals(listOf("Ayşe"), analyze("Toplantıdan sonra Ayşe'yi ara").only<NoteSuggestion.Person>().map { it.name })
        assertEquals(listOf("Mehmet"), analyze("Mehmet ile konuş").only<NoteSuggestion.Person>().map { it.name })
        assertTrue(analyze("Ankara'ya git, sonra Cuma'yı bekle").only<NoteSuggestion.Person>().isEmpty())
        assertTrue(analyze("Mehmet ile konuş", tags = setOf("mehmet")).only<NoteSuggestion.Person>().isEmpty())
    }
}
