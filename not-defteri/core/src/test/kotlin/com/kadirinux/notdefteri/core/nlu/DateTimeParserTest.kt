package com.kadirinux.notdefteri.core.nlu

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test
import java.time.LocalDateTime

class DateTimeParserTest {
    // 30 Aralık 2026 Çarşamba, 10:15
    private val now = LocalDateTime.of(2026, 12, 30, 10, 15)

    private fun check(input: String, expected: String) =
        assertEquals(input, LocalDateTime.parse(expected), DateTimeParser.parse(input, now)?.dateTime)

    private fun checkNone(input: String) = assertNull(input, DateTimeParser.parse(input, now))

    @Test fun should_parseTurkishClockTimes_when_dateIsToday() {
        check("bugün 4'te randevum var", "2026-12-30T16:00")
        check("Bugün 4’te randevum var", "2026-12-30T16:00")
        check("bugün saat 16:30'da toplantı", "2026-12-30T16:30")
        check("bugün 16.30'da toplantı", "2026-12-30T16:30")
        check("bu akşam 8'de yemek", "2026-12-30T20:00")
        check("saat 9'da toplantı", "2026-12-30T21:00")
        check("saat 11'de toplantı", "2026-12-30T11:00")
    }

    @Test fun should_parseSpokenNumbers_when_textComesFromSpeech() {
        check("bugün saat dörtte randevum var", "2026-12-30T16:00")
        check("bugün dörtte randevum var", "2026-12-30T16:00")
        check("yarın saat on beş otuzda sınav", "2026-12-31T15:30")
        check("yarın saat dört buçukta diş hekimi", "2026-12-31T16:30")
        check("yarın akşam sekizde sinema", "2026-12-31T20:00")
        check("yarın sabah dokuzda toplantı", "2026-12-31T09:00")
        check("saat dörde çeyrek kala çıkış", "2026-12-30T15:45")
        check("bugün dördü yirmi geçe buluşma", "2026-12-30T16:20")
    }

    @Test fun should_resolveDates_when_expressedInTurkish() {
        check("cuma günü 14:00 sunum", "2027-01-01T14:00")
        check("haftaya salı 10'da doktor", "2027-01-05T10:00")
        check("15 Ocak'ta sınav", "2027-01-15T09:00")
        check("15.01.2027 saat 13:00 uçuş", "2027-01-15T13:00")
        check("öbür gün 3'te görüşme", "2027-01-01T15:00")
        check("yarın akşam arkadaşlarla yemek", "2026-12-31T19:00")
        check("pazartesi öğleden sonra 3'te toplantı", "2027-01-04T15:00")
    }

    @Test fun should_resolveRelativeExpressions() {
        check("2 saat sonra ilacı al", "2026-12-30T12:15")
        check("yarım saat sonra ara", "2026-12-30T10:45")
        check("on dakika sonra fırını kapat", "2026-12-30T10:25")
        check("3 gün sonra 15:00'te teslim", "2027-01-02T15:00")
        check("in 20 minutes call mom", "2026-12-30T10:35")
    }

    @Test fun should_parseEnglishExpressions() {
        check("meeting tomorrow at 4 pm", "2026-12-31T16:00")
        check("dentist on Friday at 9:30", "2027-01-01T09:30")
        check("tonight at 8 dinner", "2026-12-30T20:00")
        check("January 15 at 3pm flight", "2027-01-15T15:00")
        check("call Ali at 5", "2026-12-30T17:00")
    }

    @Test fun should_moveToNextDay_when_timeAlreadyPassed() = check("sabah 8'de koşu", "2026-12-31T08:00")

    @Test fun should_ignoreNumbers_when_theyAreNotTimes() {
        checkNone("2.50 lira harcadım")
        checkNone("4 elma ve 3 armut al")
        checkNone("10 kişi geldi")
        checkNone("onda bir sorun var")
        checkNone("birde ekmek al")
        assertEquals(false, DateTimeParser.parse("yarın 4 elma al", now)!!.hasTime)
    }

    @Test fun should_rejectInvalidDate() = checkNone("31.02.2027 ödeme")
}
