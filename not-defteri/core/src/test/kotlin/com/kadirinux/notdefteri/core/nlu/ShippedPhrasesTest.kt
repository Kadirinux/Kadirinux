package com.kadirinux.notdefteri.core.nlu

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import java.io.File
import java.time.LocalDateTime
import javax.xml.parsers.DocumentBuilderFactory
import kotlin.reflect.KClass

/** Ekranda örnek diye gösterilen cümleler gerçekten çalışmalı; iki dilin metin dosyasını doğrudan okur. */
class ShippedPhrasesTest {
    private val now = LocalDateTime.of(2026, 12, 30, 10, 15)
    private val languages = listOf("values", "values-tr").associateWith(::readStrings)

    private fun readStrings(folder: String): Map<String, String> {
        val file = File("../app/src/main/res/$folder/strings.xml")
        val nodes = DocumentBuilderFactory.newInstance().newDocumentBuilder().parse(file).getElementsByTagName("string")
        return (0 until nodes.length).associate { index ->
            val node = nodes.item(index)
            node.attributes.getNamedItem("name").nodeValue to node.textContent.replace("\\'", "'")
        }
    }

    @Test fun should_understandEveryExampleCommand() {
        val expected: Map<String, KClass<out NoteCommand>> = mapOf(
            "example_create" to NoteCommand.Create::class, "example_append" to NoteCommand.Append::class,
            "example_move" to NoteCommand.Move::class, "example_tag" to NoteCommand.Tag::class,
            "example_remind" to NoteCommand.Remind::class, "example_search" to NoteCommand.Search::class,
            "example_delete" to NoteCommand.Delete::class,
        )
        for ((folder, strings) in languages) for ((key, type) in expected) {
            val phrase = strings.getValue(key)
            assertEquals("$folder: $phrase", type, CommandParser.parse(phrase, now)?.let { it::class })
        }
    }

    @Test fun should_parseQuickReminderTimes() {
        for ((folder, strings) in languages) for (key in listOf("in_one_hour", "tomorrow_morning", "tomorrow_evening")) {
            val phrase = strings.getValue(key)
            assertTrue("$folder: $phrase", DateTimeParser.parse(phrase, now)?.hasTime == true)
        }
    }

    @Test fun should_haveSameKeysAndPlaceholders_inBothLanguages() {
        val placeholder = Regex("%\\d\\$[ds]")
        val english = languages.getValue("values") - "app_name"
        val turkish = languages.getValue("values-tr")
        assertEquals(english.keys, turkish.keys)
        for ((key, text) in english) {
            assertEquals(key, placeholder.findAll(text).map { it.value }.toSet(), placeholder.findAll(turkish.getValue(key)).map { it.value }.toSet())
        }
    }
}
