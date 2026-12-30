package com.kadirinux.notdefteri.core.nlu

import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.core.text.folded
import com.kadirinux.notdefteri.core.text.foldedWords
import com.kadirinux.notdefteri.core.text.sentences
import java.time.LocalDateTime

/** Not analizinden çıkan, tek dokunuşla uygulanabilen öneriler. */
sealed interface NoteSuggestion {
    /** Aynı önerinin kapatıldıktan sonra tekrar gösterilmemesi için kararlı anahtar. */
    val key: String

    data class Reminder(val title: String, val at: LocalDateTime, val hasTime: Boolean) : NoteSuggestion {
        override val key: String get() = "reminder:${title.folded()}:$at"
    }

    data class Checklist(val lines: List<String>) : NoteSuggestion {
        override val key: String get() = "checklist:${lines.joinToString("|").folded()}"
    }

    data class Person(val name: String) : NoteSuggestion {
        override val key: String get() = "person:${name.folded()}"
    }

    data class Tag(val name: String) : NoteSuggestion {
        override val key: String get() = "tag:${name.folded()}"
    }
}

/** Notu cihaz üzerinde kurallarla inceler. Ağ ya da model kullanmaz, bu yüzden her kayıtta çalışabilir. */
object NoteAnalyzer {
    private const val MAX_REMINDERS = 3
    private const val MAX_TITLE_LENGTH = 80

    private val PAST_CUES = Regex(
        "\\b(?:dun|gecen (?:hafta|ay|yil|gun)|yesterday|last (?:week|month|year))\\b",
    )
    // Tarihi olan ama saati olmayan cümle ancak bir olay ya da görev içeriyorsa hatırlatıcıya değer.
    private val EVENT_CUES = Regex(
        "\\b(?:randevu|toplanti|sinav|vize|final|odev|teslim|son gun|dogum gunu|dugun|ucus|ucak|otobus|bulus|gorusme|" +
            "mac|konser|doktor|disci|fatura|odeme|kira|appointment|meeting|exam|deadline|due|birthday|flight|call|" +
            "interview|doctor|dentist|payment|rent)\\w*",
    )
    private val TASK_CUES = Regex(
        "\\b(?:\\w+(?:mali|meli)(?:yim|yiz)?|unutma\\w*|yapilacak|lazim|gerek(?:iyor|li)?|hatirla\\w*|" +
            "to ?do|need to|have to|must|remember to|don't forget)\\b" +
            "|\\b(?:al|ara|gonder|yaz|ode|hazirla|tamamla|bitir|oku|temizle|yikat|iptal et|satin al)$",
    )
    private val TITLE_NAMES = Regex("\\b(\\p{Lu}\\p{Ll}+(?: \\p{Lu}\\p{Ll}+)?) (?:Bey|Hanım|Hoca|Abi|Abla|Usta)\\b")
    private val ACTION_NAMES = Regex(
        "(?<![.!?\\n] )(?<!^)\\b(\\p{Lu}\\p{Ll}{2,})(?:['’](?:yi|yı|yu|yü|i|ı|u|ü|e|a|ye|ya|le|la|yle|yla|den|dan|nin|nın)| ile\\b)",
    )
    private val LEADING_NAMES = Regex(
        "(?:^|[\\n.!?] ?)(\\p{Lu}\\p{Ll}{2,})(?:['’](?:yi|yı|yu|yü|i|ı|u|ü|e|a|ye|ya|le|la|yle|yla)| ile) (?=\\p{Ll})",
    )
    private val ENGLISH_NAMES = Regex("\\b(?:with|call|meet|email|ask) (\\p{Lu}\\p{Ll}{2,})\\b")
    private val NON_PEOPLE = setOf(
        "pazartesi", "sali", "carsamba", "persembe", "cuma", "cumartesi", "pazar", "ocak", "subat", "mart", "nisan",
        "mayis", "haziran", "temmuz", "agustos", "eylul", "ekim", "kasim", "aralik", "monday", "tuesday", "wednesday",
        "thursday", "friday", "saturday", "sunday", "istanbul", "ankara", "izmir", "bursa", "antalya", "turkiye",
        "saat", "bugun", "yarin", "google", "whatsapp", "instagram",
    )

    fun analyze(title: String, body: RichText, now: LocalDateTime, existingTags: Set<String> = emptySet()): List<NoteSuggestion> {
        val fullText = if (title.isBlank()) body.text else "$title\n${body.text}"
        val tagged = existingTags.map(String::folded).toSet()
        return buildList {
            addAll(findReminders(fullText, now))
            findChecklist(body)?.let(::add)
            findPeople(fullText).filter { it.folded() !in tagged }.take(2).forEach { add(NoteSuggestion.Person(it)) }
        }
    }

    private fun findReminders(text: String, now: LocalDateTime): List<NoteSuggestion.Reminder> =
        text.sentences().asSequence()
            .filterNot { it.startsWith(RichText.CHECKED.trim()) }
            .mapNotNull { sentence -> reminderFrom(sentence, now) }
            .distinctBy { it.at to it.title }
            .take(MAX_REMINDERS)
            .toList()

    private fun reminderFrom(sentence: String, now: LocalDateTime): NoteSuggestion.Reminder? {
        val folded = sentence.folded()
        if (PAST_CUES.containsMatchIn(folded)) return null
        val match = DateTimeParser.parse(sentence, now) ?: return null
        val isRelevant = match.hasTime || EVENT_CUES.containsMatchIn(folded) || TASK_CUES.containsMatchIn(folded)
        if (!isRelevant || !match.dateTime.isAfter(now)) return null
        return NoteSuggestion.Reminder(ReminderTitle.from(sentence, match.ranges, MAX_TITLE_LENGTH), match.dateTime, match.hasTime)
    }

    private fun findChecklist(body: RichText): NoteSuggestion.Checklist? {
        val plainLines = body.text.lines().map(String::trim)
            .filter { it.isNotEmpty() && RichText.LINE_PREFIXES.none { prefix -> it.startsWith(prefix.trim()) } }
        val tasks = plainLines.filter { it.length <= 100 && TASK_CUES.containsMatchIn(it.folded().trimEnd('.', '!')) }
        return tasks.takeIf { it.size >= 2 }?.let(NoteSuggestion::Checklist)
    }

    private fun findPeople(text: String): List<String> =
        listOf(TITLE_NAMES, ACTION_NAMES, LEADING_NAMES, ENGLISH_NAMES)
            .flatMap { regex -> regex.findAll(text).map { it.groupValues[1] } }
            .filter { name -> name.foldedWords().none(NON_PEOPLE::contains) }
            .distinctBy(String::folded)
}

/** Cümleden zaman ifadesini çıkarıp hatırlatıcı başlığı üretir. */
internal object ReminderTitle {
    private val EDGE_WORDS = setOf("saat", "de", "da", "at", "on", "icin", "su")

    fun from(sentence: String, timeRanges: List<IntRange>, maxLength: Int): String {
        val withoutTime = StringBuilder()
        sentence.forEachIndexed { index, char -> if (timeRanges.none { index in it }) withoutTime.append(char) }
        val words = withoutTime.toString()
            .removePrefix(RichText.UNCHECKED.trim()).removePrefix(RichText.BULLET.trim())
            .split(Regex("\\s+")).filter(String::isNotBlank)
            .dropWhile { it.trim(',', ':', '-').folded() in EDGE_WORDS }
        val cleaned = words.joinToString(" ").trim(' ', ',', '.', ':', ';', '-', '\'', '!')
        val title = cleaned.ifEmpty { sentence.trim() }
        return title.replaceFirstChar { if (it == 'i') "İ".takeIf { sentence.hasTurkishLetters() } ?: "I" else it.uppercase() }
            .take(maxLength)
    }

    private fun String.hasTurkishLetters(): Boolean = any { it in "çğıöşüÇĞİÖŞÜ" }
}
