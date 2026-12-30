package com.kadirinux.notdefteri.core.nlu

import com.kadirinux.notdefteri.core.text.folded
import java.time.DateTimeException
import java.time.DayOfWeek
import java.time.LocalDate
import java.time.LocalDateTime
import java.time.LocalTime
import java.time.temporal.TemporalAdjusters

/** Metinde bulunan bir zaman ifadesi. [ranges], ifadenin özgün metinde kapladığı yerlerdir. */
data class DateTimeMatch(
    val dateTime: LocalDateTime,
    val hasDate: Boolean,
    val hasTime: Boolean,
    val ranges: List<IntRange>,
)

/**
 * Türkçe ve İngilizce tarih/saat ifadelerini kural tabanlı çözer. Sadeleştirilmiş metinle çalıştığı için
 * hem "4'te" hem de ses tanımadan gelen "dörtte" biçimini anlar.
 */
object DateTimeParser {
    private val DEFAULT_TIME: LocalTime = LocalTime.of(9, 0)

    private enum class DayPart { MORNING, NOON, AFTERNOON, EVENING, NIGHT }
    private data class DateHit(val date: LocalDate, val range: IntRange)
    private data class TimeHit(val hour: Int, val minute: Int, val isExact: Boolean, val range: IntRange)
    private data class PartHit(val part: DayPart, val range: IntRange)

    fun parse(input: String, now: LocalDateTime): DateTimeMatch? {
        val text = input.folded()
        parseRelative(text, now)?.let { return it }

        val dayPart = findDayPart(text)
        val date = findDate(text, now.toLocalDate())
        val time = findTime(text, date?.range, dayPart?.range)
        val ranges = listOfNotNull(date?.range, dayPart?.range, time?.range)

        return when {
            time != null -> {
                val dateTime = resolveTime(time, date?.date, dayPart?.part, now)
                DateTimeMatch(dateTime, date != null, true, ranges)
            }
            dayPart != null && (date != null || dayPart.part.isExplicitlyToday(text, dayPart.range)) -> {
                val day = date?.date ?: now.toLocalDate()
                DateTimeMatch(day.atTime(dayPart.part.defaultTime()), date != null, true, ranges)
            }
            date != null -> DateTimeMatch(date.date.atTime(DEFAULT_TIME), true, false, ranges)
            else -> null
        }
    }

    // --- Göreli ifadeler: "2 saat sonra", "yarım saate", "in 10 minutes" ---

    private val RELATIVE_TR = Regex(
        "\\b(\\d{1,3}|yarim|bir bucuk|${NumberWords.PATTERN}) (dakika|dk|saat|gun|hafta|ay)" +
            "(?: (?:sonra(?:ya|sina)?|icinde)|(?:ya|ye|e) )\\b",
    )
    private val RELATIVE_EN = Regex(
        "\\bin (\\d{1,3}|an?|half an|one|two|three|four|five|ten|fifteen|twenty|thirty) (minute|min|hour|day|week|month)s?\\b",
    )
    private val ENGLISH_NUMBERS = mapOf(
        "a" to 1, "an" to 1, "one" to 1, "two" to 2, "three" to 3, "four" to 4, "five" to 5,
        "ten" to 10, "fifteen" to 15, "twenty" to 20, "thirty" to 30,
    )

    private fun parseRelative(text: String, now: LocalDateTime): DateTimeMatch? {
        val match = RELATIVE_TR.find(text) ?: RELATIVE_EN.find(text) ?: return null
        val (amountText, unit) = match.destructured
        val isHour = unit == "saat" || unit == "hour"
        val minutes = when {
            isHour && (amountText == "yarim" || amountText == "half an") -> 30L
            isHour && amountText == "bir bucuk" -> 90L
            else -> null
        }
        val amount = amountText.toLongOrNull() ?: ENGLISH_NUMBERS[amountText]?.toLong()
            ?: NumberWords.parse(amountText)?.toLong()
        val base = now.withSecond(0).withNano(0)
        val isDayBased = unit in setOf("gun", "hafta", "ay", "day", "week", "month")
        val target = when {
            minutes != null -> base.plusMinutes(minutes)
            amount == null -> return null
            isHour -> base.plusHours(amount)
            unit in setOf("dakika", "dk", "minute", "min") -> base.plusMinutes(amount)
            unit in setOf("gun", "day") -> base.plusDays(amount)
            unit in setOf("hafta", "week") -> base.plusWeeks(amount)
            else -> base.plusMonths(amount)
        }
        if (!isDayBased) return DateTimeMatch(target, hasDate = true, hasTime = true, listOf(match.range))

        // "3 gün sonra 15:00'te": gün göreli, saat ayrıca verilmiş olabilir.
        val part = findDayPart(text)
        val time = findTime(text, match.range, part?.range)
        val ranges = listOfNotNull(match.range, part?.range, time?.range)
        val resolved = when {
            time != null -> resolveTime(time, target.toLocalDate(), part?.part, now)
            part != null -> target.toLocalDate().atTime(part.part.defaultTime())
            else -> target.toLocalDate().atTime(DEFAULT_TIME)
        }
        return DateTimeMatch(resolved, true, time != null || part != null, ranges)
    }

    // --- Tarih ---

    private val WEEKDAYS = mapOf(
        "pazartesi" to DayOfWeek.MONDAY, "sali" to DayOfWeek.TUESDAY, "carsamba" to DayOfWeek.WEDNESDAY,
        "persembe" to DayOfWeek.THURSDAY, "cumartesi" to DayOfWeek.SATURDAY, "cuma" to DayOfWeek.FRIDAY,
        "pazar" to DayOfWeek.SUNDAY, "monday" to DayOfWeek.MONDAY, "tuesday" to DayOfWeek.TUESDAY,
        "wednesday" to DayOfWeek.WEDNESDAY, "thursday" to DayOfWeek.THURSDAY, "friday" to DayOfWeek.FRIDAY,
        "saturday" to DayOfWeek.SATURDAY, "sunday" to DayOfWeek.SUNDAY,
    )
    private val MONTHS = listOf(
        listOf("ocak", "january", "jan"), listOf("subat", "february", "feb"), listOf("mart", "march", "mar"),
        listOf("nisan", "april", "apr"), listOf("mayis", "may"), listOf("haziran", "june", "jun"),
        listOf("temmuz", "july", "jul"), listOf("agustos", "august", "aug"), listOf("eylul", "september", "sep"),
        listOf("ekim", "october", "oct"), listOf("kasim", "november", "nov"), listOf("aralik", "december", "dec"),
    ).flatMapIndexed { index, names -> names.map { it to index + 1 } }.toMap()

    private val MONTH_PATTERN = MONTHS.keys.sortedByDescending(String::length).joinToString("|")
    private val DAY_MONTH =
        Regex("\\b(\\d{1,2})(?:st|nd|rd|th)? (?:of )?($MONTH_PATTERN)(?:'?[a-z]{1,3})?\\b(?: (20\\d{2}))?")
    private val MONTH_DAY = Regex("\\b($MONTH_PATTERN) (\\d{1,2})(?:st|nd|rd|th)?\\b(?:,? (20\\d{2}))?")
    private val NUMERIC_DATE = Regex("\\b(\\d{1,2})[./](\\d{1,2})[./](20\\d{2}|\\d{2})\\b")
    private val ISO_DATE = Regex("\\b(20\\d{2})-(\\d{2})-(\\d{2})\\b")
    private val DAY_AFTER_TOMORROW = Regex("\\b(?:obur gun|yarindan sonra(?:ki gun)?|ertesi gun|day after tomorrow)\\b")
    private val TOMORROW = Regex("\\b(?:yarin(?:ki)?|tomorrow)\\b")
    private val TODAY = Regex("\\b(?:bugun(?:ku)?|today|tonight|bu (?:sabah|ogle|aksam|gece))\\b")
    private val NEXT_WEEK = Regex("\\b(?:haftaya|gelecek hafta|onumuzdeki hafta|next week)\\b")
    private val WEEKDAY = Regex(
        "\\b(haftaya |gelecek (?:hafta )?|onumuzdeki hafta |next )?(${WEEKDAYS.keys.joinToString("|")})" +
            "(?: gunu|'?(?:ye|ya|yi|e|a|i|si|leyin))?\\b",
    )

    private fun findDate(text: String, today: LocalDate): DateHit? {
        ISO_DATE.find(text)?.let { match ->
            val (year, month, day) = match.destructured
            safeDate(year.toInt(), month.toInt(), day.toInt())?.let { return DateHit(it, match.range) }
        }
        NUMERIC_DATE.find(text)?.let { match ->
            val (day, month, year) = match.destructured
            val fullYear = year.toInt().let { if (it < 100) 2000 + it else it }
            safeDate(fullYear, month.toInt(), day.toInt())?.let { return DateHit(it, match.range) }
        }
        DAY_MONTH.find(text)?.let { match ->
            val (day, month, year) = match.destructured
            upcomingDate(day.toInt(), MONTHS.getValue(month), year, today)?.let { return DateHit(it, match.range) }
        }
        MONTH_DAY.find(text)?.let { match ->
            val (month, day, year) = match.destructured
            upcomingDate(day.toInt(), MONTHS.getValue(month), year, today)?.let { return DateHit(it, match.range) }
        }
        DAY_AFTER_TOMORROW.find(text)?.let { return DateHit(today.plusDays(2), it.range) }
        TOMORROW.find(text)?.let { return DateHit(today.plusDays(1), it.range) }
        WEEKDAY.find(text)?.let { match ->
            val day = WEEKDAYS.getValue(match.groupValues[2])
            val qualifier = match.groupValues[1].trim()
            val date = if (qualifier.isEmpty() || qualifier == "next") {
                today.with(TemporalAdjusters.next(day))
            } else {
                // "haftaya salı": bir sonraki takvim haftasının salısı.
                today.with(TemporalAdjusters.next(DayOfWeek.MONDAY)).with(TemporalAdjusters.nextOrSame(day))
            }
            return DateHit(date, match.range)
        }
        NEXT_WEEK.find(text)?.let { return DateHit(today.plusWeeks(1), it.range) }
        TODAY.find(text)?.let { return DateHit(today, it.range) }
        return null
    }

    private fun upcomingDate(day: Int, month: Int, year: String, today: LocalDate): LocalDate? {
        if (year.isNotEmpty()) return safeDate(year.toInt(), month, day)
        val candidate = safeDate(today.year, month, day) ?: return safeDate(today.year + 1, month, day)
        return if (candidate.isBefore(today)) safeDate(today.year + 1, month, day) else candidate
    }

    private fun safeDate(year: Int, month: Int, day: Int): LocalDate? = try {
        LocalDate.of(year, month, day)
    } catch (_: DateTimeException) {
        null // "31.02.2027" gibi geçersiz tarih: ifade tarih sayılmaz.
    }

    // --- Saat ---

    private val LOCATIVE = "(?:'?(?:de|da|te|ta|e|a|ye|ya|den|dan|ten|tan))"
    private val CLOCK = Regex("\\b(?:(saat(?:i)?|at|@) ?)?([01]?\\d|2[0-3])([:.])([0-5]\\d)(?!\\d|[./]\\d)$LOCATIVE?(?: ?(am|pm))?\\b")
    private val ENGLISH_TIME = Regex("\\b(?:at )?(1[0-2]|[1-9]) ?(am|pm|o'clock)\\b|\\bat (2[0-3]|1\\d|\\d)\\b(?! ?%)")
    private val DIGIT_HOUR = Regex(
        "\\b(saat )?(2[0-3]|1\\d|0?\\d)(?: (bucuk)(?:ta)?|('(?:de|da|te|ta|e|a|ye|ya))(?: (kadar|kisi|tane))?|(?:de|da|te|ta))?\\b(?![:./]\\d)",
    )
    private val WORD_HOUR = Regex("\\b(saat )?(${NumberWords.HOUR_PATTERN})(?: (bucuk)(ta)?|(de|da|te|ta))?(?: (${NumberWords.MINUTE_PATTERN})(?:de|da|te|ta)?)?\\b")
    private val OFFSET_HOUR = Regex(
        "\\b(?:saat )?(\\d{1,2}|${NumberWords.HOUR_PATTERN})'?(?:yi|yu|i|u|ye|ya|e|a) (ceyrek|\\d{1,2}|${NumberWords.MINUTE_PATTERN}) (kala|var|gece)\\b",
    )

    private fun findTime(text: String, date: IntRange?, part: IntRange?): TimeHit? {
        val blocked = listOfNotNull(date)
        fun Regex.hits() = findAll(text).filter { match -> blocked.none { it.overlaps(match.range) } }

        OFFSET_HOUR.hits().forEach { match ->
            val hour = hourValue(match.groupValues[1]) ?: return@forEach
            val minutes = if (match.groupValues[2] == "ceyrek") 15 else hourValue(match.groupValues[2]) ?: return@forEach
            if (hour > 23 || minutes !in 1..59) return@forEach
            val isPast = match.groupValues[3] == "gece"
            return if (isPast) TimeHit(hour, minutes, false, match.range)
            else TimeHit((hour + 23) % 24, 60 - minutes, false, match.range)
        }
        CLOCK.hits().forEach { match ->
            val hasSuffix = match.value.contains('\'') || match.groupValues[1].isNotEmpty()
            // "2.50 lira" saat değildir: noktalı yazım ancak "saat" ya da ek ile kabul edilir.
            if (match.groupValues[3] == "." && !hasSuffix && match.groupValues[5].isEmpty()) return@forEach
            val hour = match.groupValues[2].toInt()
            return TimeHit(applyMeridiem(hour, match.groupValues[5]), match.groupValues[4].toInt(), true, match.range)
        }
        ENGLISH_TIME.hits().firstOrNull()?.let { match ->
            val meridiem = match.groupValues[2]
            val hour = (match.groupValues[1].ifEmpty { match.groupValues[3] }).toInt()
            return TimeHit(applyMeridiem(hour, meridiem), 0, meridiem == "am" || meridiem == "pm", match.range)
        }
        DIGIT_HOUR.hits().forEach { match ->
            val hasCue = match.groupValues[1].isNotEmpty() || match.follows(part) || match.follows(date, text)
            val isLocative = Regex("\\d'?(?:de|da|te|ta)$").containsMatchIn(match.value)
            val isHalf = match.groupValues[3].isNotEmpty()
            val isQuantity = match.groupValues[5] == "kisi" || match.groupValues[5] == "tane"
            if (isQuantity || !(match.groupValues[1].isNotEmpty() || isLocative || (hasCue && (isHalf || match.isAtWordEnd(text))))) {
                return@forEach
            }
            return TimeHit(match.groupValues[2].toInt(), if (isHalf) 30 else 0, false, match.range)
        }
        WORD_HOUR.hits().forEach { match ->
            // "onda", "birde" gibi sözcükler günlük dilde de geçer; bu yüzden bağlam şarttır.
            val hasSuffix = match.groupValues[4].isNotEmpty() || match.groupValues[5].isNotEmpty() ||
                match.value.contains("bucuk") || match.groupValues[6].isNotEmpty()
            val hasContext = match.groupValues[1].isNotEmpty() || match.follows(part) || match.follows(date, text)
            if (!hasContext || (!hasSuffix && match.groupValues[1].isEmpty() && !match.follows(part))) return@forEach
            val hour = NumberWords.parse(match.groupValues[2]) ?: return@forEach
            val minute = when {
                match.groupValues[3].isNotEmpty() -> 30
                match.groupValues[6].isNotEmpty() -> NumberWords.parse(match.groupValues[6]) ?: 0
                else -> 0
            }
            if (hour in 0..23) return TimeHit(hour, minute, false, match.range)
        }
        return null
    }

    /** Eşleşme, [range] ifadesinin hemen ardından mı geliyor? ("yarın 4", "akşam sekiz") */
    private fun MatchResult.follows(range: IntRange?, text: String? = null): Boolean {
        if (range == null || this.range.first <= range.last) return false
        if (text == null) return this.range.first - range.last <= 2
        // Tarih ile saat arasında "Ali ile" gibi kısa bir ifade olabilir ama cümle sınırı olamaz.
        val between = text.substring(range.last + 1, this.range.first)
        return between.length <= MAX_DATE_TIME_GAP && between.none { it in ".!?\n" }
    }

    /** Çıplak sayı ancak ardından isim gelmiyorsa saattir: "yarın 4 elma al" bir saat değildir. */
    private fun MatchResult.isAtWordEnd(text: String): Boolean {
        val rest = text.substring(range.last + 1).trimStart()
        return value.contains('\'') || rest.isEmpty() || rest.first() in ",.;!?-"
    }

    private fun hourValue(value: String): Int? = value.toIntOrNull() ?: NumberWords.parse(value)

    private fun applyMeridiem(hour: Int, meridiem: String): Int = when (meridiem) {
        "pm" -> if (hour < 12) hour + 12 else hour
        "am" -> if (hour == 12) 0 else hour
        else -> hour
    }

    private fun resolveTime(time: TimeHit, date: LocalDate?, part: DayPart?, now: LocalDateTime): LocalDateTime {
        val day = date ?: now.toLocalDate()
        val hour = disambiguateHour(time, part, isToday = day == now.toLocalDate(), now)
        // "gece 12", o günün sonundaki gece yarısıdır.
        val isMidnight = part == DayPart.NIGHT && time.hour == 12
        val resolved = day.atTime(if (isMidnight) 0 else hour, time.minute).plusDays(if (isMidnight) 1 else 0)
        // Tarih söylenmemiş ve saat geçmişse bir sonraki gün kastedilir.
        return if (date == null && !resolved.isAfter(now)) resolved.plusDays(1) else resolved
    }

    private fun disambiguateHour(time: TimeHit, part: DayPart?, isToday: Boolean, now: LocalDateTime): Int {
        val hour = time.hour
        if (hour == 0 || hour > 12) return hour
        return when (part) {
            DayPart.MORNING -> if (hour == 12) 0 else hour
            DayPart.NOON -> if (hour in 1..4) hour + 12 else hour
            DayPart.AFTERNOON, DayPart.EVENING -> if (hour < 12) hour + 12 else hour
            DayPart.NIGHT -> if (hour in 7..11) hour + 12 else hour
            null -> when {
                hour == 12 -> 12
                time.isExact && time.range.last - time.range.first >= 4 && hour >= 7 -> hour
                // "4'te randevum var" günlük kullanımda neredeyse her zaman öğleden sonradır.
                hour <= LAST_AFTERNOON_HOUR -> hour + 12
                isToday && now.toLocalTime() >= LocalTime.of(hour, time.minute) -> hour + 12
                else -> hour
            }
        }
    }

    // --- Günün bölümü ---

    private val DAY_PARTS = listOf(
        DayPart.AFTERNOON to Regex("\\b(?:ogleden sonra|ikindi(?:de)?|(?:in the |this )?afternoon)\\b"),
        DayPart.MORNING to Regex("\\b(?:sabah(?:leyin|a|i)?|ogleden once|(?:in the |this )?morning)\\b"),
        DayPart.NOON to Regex("\\b(?:ogle(?:n|yin|ne)?|(?:at )?noon)\\b"),
        DayPart.EVENING to Regex("\\b(?:aksam(?:a|leyin|ustu)?|(?:in the |this )?evening)\\b"),
        DayPart.NIGHT to Regex("\\b(?:gece(?:leyin|ye)?|tonight|at night)\\b"),
    )

    private fun findDayPart(text: String): PartHit? = DAY_PARTS.firstNotNullOfOrNull { (part, regex) ->
        regex.findAll(text).firstOrNull { !it.isPastMinuteSuffix(text) }?.let { PartHit(part, it.range) }
    }

    /** "dördü çeyrek geçe" içindeki "gece" gün bölümü değildir. */
    private fun MatchResult.isPastMinuteSuffix(text: String): Boolean =
        value == "gece" && OFFSET_HOUR.findAll(text).any { range.last <= it.range.last && range.first >= it.range.first }

    private fun DayPart.defaultTime(): LocalTime = when (this) {
        DayPart.MORNING -> LocalTime.of(9, 0)
        DayPart.NOON -> LocalTime.of(12, 0)
        DayPart.AFTERNOON -> LocalTime.of(15, 0)
        DayPart.EVENING -> LocalTime.of(19, 0)
        DayPart.NIGHT -> LocalTime.of(22, 0)
    }

    private fun DayPart.isExplicitlyToday(text: String, range: IntRange): Boolean =
        text.substring(0, range.first).endsWith("bu ") || text.substring(range).startsWith("this ") ||
            text.substring(range) == "tonight"

    private fun IntRange.overlaps(other: IntRange): Boolean = first <= other.last && other.first <= last

    private const val LAST_AFTERNOON_HOUR = 7
    private const val MAX_DATE_TIME_GAP = 30
}
