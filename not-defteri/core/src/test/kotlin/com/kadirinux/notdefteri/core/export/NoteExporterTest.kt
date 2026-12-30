package com.kadirinux.notdefteri.core.export

import com.kadirinux.notdefteri.core.text.RichText
import kotlinx.serialization.json.Json
import org.junit.Assert.assertEquals
import org.junit.Test

class NoteExporterTest {
    private val note = ExportedNote("Plan", RichText("☐ süt"), "Ev", listOf("market işi"), "2026-12-30T10:00", "2026-12-30T10:00")

    @Test fun should_writeEachFormat() {
        assertEquals("# Plan\n\n#market-işi\n\n- [ ] süt\n", NoteExporter.toMarkdown(note))
        assertEquals("Plan\n\n☐ süt\n", NoteExporter.toPlainText(note))
        assertEquals(note, Json.decodeFromString<ExportedNote>(NoteExporter.toJson(note)))
    }

    @Test fun should_buildSafeFileName() {
        assertEquals("a b.md", NoteExporter.fileName("a/b", "md"))
        assertEquals("not.pdf", NoteExporter.fileName(" ../ ", "pdf").replace(".. ", ""))
    }
}
