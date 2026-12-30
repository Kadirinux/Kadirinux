package com.kadirinux.notdefteri.core.nlu

import com.kadirinux.notdefteri.core.text.folded
import java.time.LocalDateTime

/** Komutun hangi nota uygulanacağı. */
sealed interface NoteTarget {
    data object Current : NoteTarget
    data object MostRecent : NoteTarget
    data class ByTitle(val query: String) : NoteTarget
}

sealed interface NoteCommand {
    data class Create(val title: String, val folder: String? = null, val isChecklist: Boolean = false) : NoteCommand
    data class Delete(val target: NoteTarget) : NoteCommand
    data class Move(val target: NoteTarget, val folder: String) : NoteCommand
    data class Append(val target: NoteTarget, val text: String) : NoteCommand
    data class Rename(val target: NoteTarget, val newTitle: String) : NoteCommand
    data class Tag(val target: NoteTarget, val tag: String) : NoteCommand
    data class Pin(val target: NoteTarget, val pinned: Boolean) : NoteCommand
    data class Remind(val title: String, val at: LocalDateTime) : NoteCommand
    data class Search(val query: String) : NoteCommand
}

/**
 * Yazılı ve sesli komutları kural tabanlı çözer. Anlaşılmayan ifade için null döner;
 * tahminle işlem yapmak yerine kullanıcıya sormak güvenlidir.
 */
object CommandParser {
    fun parse(input: String, now: LocalDateTime): NoteCommand? {
        val command = CommandText(clean(input))
        if (command.original.isEmpty()) return null
        return parseReminder(command, now) ?: RULES.firstNotNullOfOrNull { rule ->
            rule.pattern.matchEntire(command.folded)?.let { rule.build(Arguments(command, it)) }
        }
    }

    private class CommandText(val original: String) {
        val folded: String = original.folded()
    }

    /** Eşleşme sadeleştirilmiş metinde yapılır, bağımsız değişkenler özgün metinden alınır. */
    private class Arguments(private val command: CommandText, private val match: MatchResult) {
        operator fun get(name: String): String {
            val range = match.groups[name]?.range ?: return ""
            return command.original.substring(range).trim(' ', '"', '“', '”', '\'', ':', ',')
        }
    }

    private class Rule(pattern: String, val build: (Arguments) -> NoteCommand?) {
        val pattern = Regex(pattern)
    }

    private val POLITE_PREFIX = Regex("^(?:hey |lutfen |please |can you |could you |bana )+")
    private val POLITE_SUFFIX = Regex("(?: lutfen| please| misin| musun|[.!?\\s])+$")

    private fun clean(input: String): String {
        val trimmed = input.trim().replace(Regex("\\s+"), " ")
        val start = POLITE_PREFIX.find(trimmed.folded())?.range?.last?.plus(1) ?: 0
        val withoutPrefix = trimmed.substring(start)
        val end = POLITE_SUFFIX.find(withoutPrefix.folded())?.range?.first ?: withoutPrefix.length
        return withoutPrefix.substring(0, end)
    }

    // Belirtme ve ilgi ekleri: "Alışveriş'i", "Toplantı notunu", "market notunun".
    private const val NOTE_TR = "(?:'?(?:n?[iu]n)?(?: adli| isimli| baslikli)? not(?:u|umu|unu)?)"
    private const val NOTE_TR_DATIVE = "(?: adli| isimli| baslikli)? not(?:una|uma|a)"
    private const val NOTE_TR_GENITIVE = "(?: adli| isimli| baslikli)? not(?:unun|umun|un)"
    private const val NOTE_EN = "(?:the |my )?"

    private val RULES: List<Rule> = listOf(
        // Yeniden adlandırma, "yap/ekle" gibi genel kurallardan önce denenmelidir.
        Rule("(?<t>.+?)$NOTE_TR_GENITIVE (?:adini|basligini|ismini) (?<v>.+?)(?: olarak)? (?:yap|degistir|duzenle|guncelle)") {
            NoteCommand.Rename(target(it["t"]), it["v"]).takeIf { rename -> rename.newTitle.isNotEmpty() }
        },
        Rule("rename $NOTE_EN(?<t>.+?)(?: note)? to (?<v>.+)") { NoteCommand.Rename(target(it["t"]), it["v"]) },

        Rule("(?<t>.+?)$NOTE_TR (?<v>.+?)(?:'?n?[iu]n)? (?:klasorune|klasore|dosyasina) (?:tasi|koy|al|at|gonder)") {
            NoteCommand.Move(target(it["t"]), it["v"])
        },
        Rule("(?:move|put) $NOTE_EN(?<t>.+?)(?: note)? (?:to|into|in) (?:the )?(?:folder )?(?<v>.+?)(?: folder)?") {
            NoteCommand.Move(target(it["t"]), it["v"])
        },

        Rule("(?<t>.+?)$NOTE_TR (?<v>.+?) (?:olarak etiketle|etiketiyle etiketle|ile etiketle|diye etiketle)") {
            NoteCommand.Tag(target(it["t"]), it["v"].removePrefix("#"))
        },
        Rule("(?<t>.+?)$NOTE_TR_DATIVE (?<v>.+?) etiketi(?:ni)? (?:ekle|koy|ver)") {
            NoteCommand.Tag(target(it["t"]), it["v"].removePrefix("#"))
        },
        Rule("tag $NOTE_EN(?<t>.+?)(?: note)? (?:as|with) (?<v>.+)") {
            NoteCommand.Tag(target(it["t"]), it["v"].removePrefix("#"))
        },

        Rule("(?<t>.+?)$NOTE_TR_DATIVE (?<v>.+?) (?:ekle|yaz|ilave et)") { NoteCommand.Append(target(it["t"]), it["v"]) },
        Rule("(?<t>.+?)$NOTE_TR_DATIVE (?:sunu |bunu )?(?:ekle|yaz)[:,]? (?<v>.+)") {
            NoteCommand.Append(target(it["t"]), it["v"])
        },
        Rule("(?:add|append) (?<v>.+?) to $NOTE_EN(?<t>.+?)(?: note)?") { NoteCommand.Append(target(it["t"]), it["v"]) },

        Rule("(?<t>.+?)$NOTE_TR (?:sabitle|basa tuttur)") { NoteCommand.Pin(target(it["t"]), pinned = true) },
        Rule("(?<t>.+?)$NOTE_TR_GENITIVE sabitle(?:mesini|nmesini) kaldir") { NoteCommand.Pin(target(it["t"]), pinned = false) },
        Rule("unpin $NOTE_EN(?<t>.+?)(?: note)?") { NoteCommand.Pin(target(it["t"]), pinned = false) },
        Rule("pin $NOTE_EN(?<t>.+?)(?: note)?") { NoteCommand.Pin(target(it["t"]), pinned = true) },

        Rule("(?<t>.+?)$NOTE_TR (?:sil|kaldir|cope at|cope tasi|cope gonder)") { NoteCommand.Delete(target(it["t"])) },
        Rule("(?:delete|remove|trash) $NOTE_EN(?<t>.+?)(?: note)?") { NoteCommand.Delete(target(it["t"])) },
        Rule("sil[:,]? (?<t>.+)") { NoteCommand.Delete(target(it["t"])) },

        Rule("(?<f>.+?) (?:klasorune|klasorunde) (?<t>.+?)(?: diye| adinda| baslikli| isimli)? (?:yeni )?(?:bir )?not (?:olustur|ekle|al|ac|yaz)") {
            NoteCommand.Create(it["t"], folder = it["f"])
        },
        Rule("(?<t>.+?)(?: diye| adinda| adli| baslikli| isimli)? (?:yeni )?(?:bir )?(?<k>yapilacaklar listesi|liste|not)(?:si|u)? (?:olustur|ekle|al|ac|yaz)") {
            NoteCommand.Create(removeLeadingArticle(it["t"]), isChecklist = it["k"].folded() != "not")
        },
        Rule("(?:yeni )?(?:bir )?(?<k>liste|not) (?:olustur|ekle|al|ac|yaz)(?:[:,]? (?<t>.+))?") {
            NoteCommand.Create(it["t"], isChecklist = it["k"].folded() == "liste")
        },
        Rule("yeni (?<k>liste|not)(?:[:,]? (?<t>.+))?") { NoteCommand.Create(it["t"], isChecklist = it["k"].folded() == "liste") },
        Rule("(?:create|new|add|make|take|write)(?: a)?(?: new)? (?<k>checklist|list|note)(?:(?: called| titled| named| about| that|:)? (?<t>.+?))?(?: in (?:the )?(?<f>.+?) folder)?") {
            NoteCommand.Create(it["t"], it["f"].ifEmpty { null }, isChecklist = it["k"].folded() != "note")
        },

        Rule("(?:notlarda|notlarimda|notlarin icinde) (?<q>.+?)(?:'?y?[iu])? (?:ara|bul)") { search(it["q"]) },
        Rule("(?<q>.+?)(?: gecen| iceren| ile ilgili| hakkindaki)? (?:notlari|notlarini|notlarimi|notunu|notu) (?:ara|bul|goster|getir|ac|listele)") { search(it["q"]) },
        Rule("(?:ara|bul)[:,]? (?<q>.+)") { search(it["q"]) },
        Rule("(?<q>.+?) (?:ara|bul)") { search(it["q"]) },
        Rule("(?:search|find|show|look for)(?: for)?(?: my| the)?(?: notes)?(?: about| for| with)? (?<q>.+?)(?: notes?)?") { search(it["q"]) },
    )

    private val REMIND_TR = Regex("(?<b>.+?) (?:hatirlat(?:ici)?(?: kur| ekle| olustur)?|icin (?:alarm|hatirlatma|hatirlatici) (?:kur|ekle|olustur))")
    private val REMIND_TR_LEADING = Regex("(?:hatirlat(?:ici|ma)?(?: kur| ekle| olustur)?)[:,]? (?<b>.+)")
    private val REMIND_EN = Regex("(?:remind me|set a reminder)(?: to| about| for)? (?<b>.+)")

    private fun parseReminder(command: CommandText, now: LocalDateTime): NoteCommand.Remind? {
        val match = listOf(REMIND_TR, REMIND_TR_LEADING, REMIND_EN)
            .firstNotNullOfOrNull { it.matchEntire(command.folded) } ?: return null
        val body = command.original.substring(match.groups["b"]!!.range)
        val time = DateTimeParser.parse(body, now) ?: return null
        val title = ReminderTitle.from(body, time.ranges, MAX_REMINDER_TITLE)
        // "annemi aramayı hatırlat" -> "Annemi arama": yükleme ekini başlıkta bırakmayız.
        return NoteCommand.Remind(title.replace(Regex("(?<=m[ae])y[ıi]$"), ""), time.dateTime).takeIf { it.at.isAfter(now) }
    }

    private fun target(text: String): NoteTarget {
        val folded = text.folded()
        return when (folded) {
            "bu", "su", "bunu", "sunu", "acik", "this", "it", "current" -> NoteTarget.Current
            "son", "en son", "sonuncu", "last", "latest", "most recent" -> NoteTarget.MostRecent
            else -> NoteTarget.ByTitle(text.trim(' ', '\'', '"'))
        }
    }

    private fun search(query: String): NoteCommand? =
        query.takeIf(String::isNotBlank)?.let(NoteCommand::Search)

    private fun removeLeadingArticle(title: String): String {
        val folded = title.folded()
        if (folded == "yeni" || folded == "bir" || folded == "yeni bir") return ""
        return if (folded.startsWith("yeni bir ")) title.substring("yeni bir ".length) else title
    }

    private const val MAX_REMINDER_TITLE = 80
}
