package com.kadirinux.notdefteri.core.text

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class RichTextEditingTest {
    private fun type(value: RichText, newText: String, cursor: Int = newText.length) =
        RichTextEditing.applyInput(value, newText, cursor)

    @Test fun should_keepSpans_when_textInsertedBefore() {
        val bold = RichTextEditing.toggleInline(RichText("ab cd"), RichStyle.BOLD, 3, 5)
        val result = type(bold, "xab cd", cursor = 1).value
        assertEquals(listOf(RichSpan(4, 6, RichStyle.BOLD)), result.spans)
    }

    @Test fun should_applyTypingStyles_when_given() {
        val result = RichTextEditing.applyInput(RichText("a"), "ab", 2, typingStyles = setOf(RichStyle.ITALIC)).value
        assertEquals(listOf(RichSpan(1, 2, RichStyle.ITALIC)), result.spans)
    }

    @Test fun should_toggleInlineOff_when_wholeRangeStyled() {
        val bold = RichTextEditing.toggleInline(RichText("abc"), RichStyle.BOLD, 0, 3)
        assertTrue(RichTextEditing.toggleInline(bold, RichStyle.BOLD, 0, 3).spans.isEmpty())
    }

    @Test fun should_continueChecklist_when_enterPressed() {
        val result = type(RichText("☑ süt"), "☑ süt\n")
        assertEquals("☑ süt\n☐ ", result.value.text)
        assertEquals(8, result.selectionStart)
    }

    @Test fun should_endList_when_enterPressedOnEmptyItem() {
        val result = type(RichText("• a\n• "), "• a\n• \n")
        assertEquals("• a\n", result.value.text)
        assertEquals(4, result.selectionStart)
    }

    @Test fun should_removeWholePrefix_when_backspaceBreaksIt() {
        val result = type(RichText("• a"), "•a", cursor = 1)
        assertEquals("a", result.value.text)
        assertEquals(0, result.selectionStart)
    }

    @Test fun should_togglePrefixes_when_multipleLinesSelected() {
        val added = RichTextEditing.toggleLinePrefix(RichText("a\n• b"), RichText.UNCHECKED, 0, 5)
        assertEquals("☐ a\n☐ b", added.value.text)
        val removed = RichTextEditing.toggleLinePrefix(added.value, RichText.UNCHECKED, 0, added.value.text.length)
        assertEquals("a\nb", removed.value.text)
    }

    @Test fun should_toggleCheckbox_when_lineHasOne() {
        assertEquals("a\n☑ b", RichTextEditing.toggleCheckboxAt(RichText("a\n☐ b"), 4)!!.text)
        assertNull(RichTextEditing.toggleCheckboxAt(RichText("a"), 0))
    }

    @Test fun should_extendHeadingToWholeLine_when_typing() {
        val heading = RichTextEditing.toggleHeading(RichText("Baş\ngövde"), 1, 1)
        assertEquals(listOf(RichSpan(0, 3, RichStyle.HEADING)), heading.spans)
        val typed = type(heading, "XBaş\ngövde", cursor = 1).value
        assertEquals(listOf(RichSpan(0, 4, RichStyle.HEADING)), typed.spans)
    }

    @Test fun should_handleEmptyText() {
        assertEquals("• ", RichTextEditing.toggleLinePrefix(RichText(), RichText.BULLET, 0, 0).value.text)
        assertEquals("", RichTextEditing.toggleHeading(RichText(), 0, 0).text)
        assertEquals("a\n", RichTextEditing.toggleHeading(RichText("a\n"), 2, 2).text)
        assertEquals("", type(RichText("abc"), "", 0).value.text)
    }

    @Test fun should_convertOnlyGivenLines_when_buildingChecklist() {
        val result = RichTextEditing.convertLinesToChecklist(RichText("a\nb\nc"), setOf("a", "c"))
        assertEquals("☐ a\nb\n☐ c", result.text)
    }

    @Test fun should_roundTripMarkdown() {
        val source = "# Başlık\n**kalın** ve _italik_ dosya_adi_2\n- madde\n- [ ] yapılacak\n- [x] bitti"
        val decoded = MarkdownCodec.decode(source)
        assertEquals("Başlık\nkalın ve italik dosya_adi_2\n• madde\n☐ yapılacak\n☑ bitti", decoded.text)
        assertEquals(decoded, MarkdownCodec.decode(MarkdownCodec.encode(decoded)))
    }

    @Test fun should_preserveLiteralMarkers_when_encoding() {
        val value = RichText("2*3*4 = 24 #etiket _x_ **y**")
        assertEquals(value, MarkdownCodec.decode(MarkdownCodec.encode(value)))
    }

    @Test fun should_mergeQuickEdits_when_undoing() {
        val history = UndoHistory("")
        history.record("a", 1_000)
        history.record("ab", 1_200)
        history.record("ab c", 5_000)
        assertEquals("ab", history.undo())
        assertEquals("", history.undo())
        assertFalse(history.canUndo)
        assertEquals("ab", history.redo())
        history.record("x", 9_000)
        assertFalse(history.canRedo)
    }

    @Test fun should_findLinks_and_parseWebClip() {
        assertEquals(setOf("alisveris"), NoteLinks.titles("bkz. [[Alışveriş]] ve [[ ]]"))
        val clip = WebClipParser.parse("Haber", "\"Alıntı metni\"\n https://www.ornek.com/a?b=1")!!
        assertEquals(WebClip("https://www.ornek.com/a?b=1", "Haber", "Alıntı metni"), clip)
        assertEquals("ornek.com", WebClipParser.parse(null, "https://www.ornek.com/x")!!.title)
        assertNull(WebClipParser.parse(null, "bağlantı yok"))
    }
}
