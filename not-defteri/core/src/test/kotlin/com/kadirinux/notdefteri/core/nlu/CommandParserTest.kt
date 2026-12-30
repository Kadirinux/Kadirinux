package com.kadirinux.notdefteri.core.nlu

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test
import java.time.LocalDateTime

class CommandParserTest {
    private val now = LocalDateTime.of(2026, 12, 30, 10, 15)
    private fun check(input: String, expected: NoteCommand?) = assertEquals(input, expected, CommandParser.parse(input, now))
    private fun title(value: String) = NoteTarget.ByTitle(value)

    @Test fun should_parseCreate() {
        check("yeni not oluştur", NoteCommand.Create(""))
        check("Alışveriş listesi oluştur", NoteCommand.Create("Alışveriş", isChecklist = true))
        check("Haftalık plan diye yeni bir not oluştur", NoteCommand.Create("Haftalık plan"))
        check("not al: Annemi aramalıyım", NoteCommand.Create("Annemi aramalıyım"))
        check("İş klasöründe Toplantı diye bir not oluştur", NoteCommand.Create("Toplantı", folder = "İş"))
        check("create a note called Trip Ideas", NoteCommand.Create("Trip Ideas"))
        check("new note called Budget in Work folder", NoteCommand.Create("Budget", folder = "Work"))
    }

    @Test fun should_parseDelete() {
        check("Alışveriş notunu sil", NoteCommand.Delete(title("Alışveriş")))
        check("lütfen bu notu sil.", NoteCommand.Delete(NoteTarget.Current))
        check("son notu çöpe at", NoteCommand.Delete(NoteTarget.MostRecent))
        check("delete the shopping note", NoteCommand.Delete(title("shopping")))
    }

    @Test fun should_parseMove() {
        check("Toplantı notunu İş klasörüne taşı", NoteCommand.Move(title("Toplantı"), "İş"))
        check("bu notu okul klasörüne taşı", NoteCommand.Move(NoteTarget.Current, "okul"))
        check("move budget note to Work folder", NoteCommand.Move(title("budget"), "Work"))
    }

    @Test fun should_parseEdits() {
        check("Alışveriş notuna süt ekle", NoteCommand.Append(title("Alışveriş"), "süt"))
        check("add milk to shopping note", NoteCommand.Append(title("shopping"), "milk"))
        check("Plan notunun adını Yeni Plan yap", NoteCommand.Rename(title("Plan"), "Yeni Plan"))
        check("rename plan to Q1 Plan", NoteCommand.Rename(title("plan"), "Q1 Plan"))
        check("bu notu sabitle", NoteCommand.Pin(NoteTarget.Current, true))
        check("unpin plan", NoteCommand.Pin(title("plan"), false))
    }

    @Test fun should_parseTag() {
        check("Toplantı notunu önemli olarak etiketle", NoteCommand.Tag(title("Toplantı"), "önemli"))
        check("bu nota #acil etiketi ekle", NoteCommand.Tag(NoteTarget.Current, "acil"))
        check("tag plan as urgent", NoteCommand.Tag(title("plan"), "urgent"))
    }

    @Test fun should_parseSearch() {
        check("bütçe notlarını bul", NoteCommand.Search("bütçe"))
        check("notlarda doktor ara", NoteCommand.Search("doktor"))
        check("search for invoices", NoteCommand.Search("invoices"))
    }

    @Test fun should_parseReminder() {
        check("yarın saat 9'da annemi aramayı hatırlat", NoteCommand.Remind("Annemi arama", LocalDateTime.of(2026, 12, 31, 9, 0)))
        check("bana 2 saat sonra ilacı hatırlat", NoteCommand.Remind("İlacı", LocalDateTime.of(2026, 12, 30, 12, 15)))
        check("remind me to call mom tomorrow at 5 pm", NoteCommand.Remind("Call mom", LocalDateTime.of(2026, 12, 31, 17, 0)))
    }

    @Test fun should_returnNull_when_commandIsUnclear() {
        check("", null)
        check("hava bugün çok güzel", null)
        check("hatırlat", null)
    }

    @Test fun should_matchTitles_when_wordsAreInflectedOrMisheard() {
        val titles = listOf("Alışveriş listesi", "Toplantı notları", "Tatil planı")
        assertEquals("Alışveriş listesi", TitleMatcher.rank("alışverişi", titles) { it }.first().item)
        assertEquals("Toplantı notları", TitleMatcher.rank("toplanti", titles) { it }.first().item)
        assertNull(TitleMatcher.rank("futbol", titles) { it }.firstOrNull())
    }
}
