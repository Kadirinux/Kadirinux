package com.kadirinux.notdefteri.core.ai

import com.kadirinux.notdefteri.core.text.foldedWords

/** Sözlük ve sözcük sıklığına dayalı, tamamen cihaz üzerinde etiket önerisi. */
object AutoTagger {
    private class Category(val turkish: String, val english: String, stems: String) {
        val stems: Set<String> = stems.split(' ').toSet()
    }

    private val CATEGORIES = listOf(
        Category("alışveriş", "shopping", "alisveris market bakkal manav ekmek sut yumurta peynir deterjan shopping grocery groceries milk bread eggs"),
        Category("toplantı", "meeting", "toplanti gundem katilimci tutanak meeting agenda attendees minutes"),
        Category("sağlık", "health", "doktor hastane ilac randevu disci tahlil recete doctor hospital medicine dentist prescription"),
        Category("okul", "school", "ders sinav odev ogretmen ogrenci universite vize lecture exam homework school teacher class"),
        Category("iş", "work", "proje musteri rapor sunum mudur ofis sozlesme project client report presentation office contract"),
        Category("finans", "finance", "fatura odeme kira banka kredi butce maas borc invoice payment rent bank budget salary debt"),
        Category("seyahat", "travel", "ucak ucus otel bilet tatil bavul pasaport vize flight hotel ticket holiday luggage passport trip"),
        Category("tarif", "recipe", "tarif malzeme firin tava karistir kasik recipe ingredients oven tablespoon"),
        Category("fikir", "idea", "fikir oneri tasarim beyin idea brainstorm concept"),
    )

    fun suggest(title: String, text: String, languageTag: String, existing: Set<String> = emptySet(), limit: Int = 3): List<String> {
        val words = (title.foldedWords() + text.foldedWords())
        if (words.isEmpty()) return emptyList()
        val isTurkish = languageTag.startsWith("tr")
        val taken = existing.flatMap(String::foldedWords).toSet()

        val categories = CATEGORIES
            .map { category -> category to words.count { word -> category.stems.any { matches(word, it) } } }
            .filter { it.second > 0 }
            .sortedByDescending { it.second }
            .map { (category, _) -> if (isTurkish) category.turkish else category.english }
        val keywords = words.filterNot(StopWords::contains)
            .filter { it.length >= 5 && it.none(Char::isDigit) }
            .groupingBy(::stem).eachCount()
            .filterValues { it >= 3 }
            .entries.sortedByDescending { it.value }
            // Kök yerine metinde geçen en kısa biçim gösterilir ("projesi" değil "proje").
            .map { (stem, _) -> originalForm(title + " " + text, stem) }

        return (categories.take(2) + keywords)
            .distinctBy { it.foldedWords() }
            .filter { it.foldedWords().none(taken::contains) }
            .take(limit)
    }

    /** Kısa kökler tam eşleşmeli; "ders" ile "dersin" tutar ama "sut" ile "sutun" tutmaz. */
    private fun matches(word: String, stem: String): Boolean =
        word == stem || (word.startsWith(stem) && (stem.length >= 5 || word.removePrefix(stem) in SHORT_SUFFIXES))

    private val SHORT_SUFFIXES = setOf("i", "u", "e", "a", "in", "un", "de", "da", "te", "ta", "ler", "lar", "si", "s", "ye", "ya")

    private fun originalForm(text: String, stem: String): String =
        Regex("\\p{L}+").findAll(text).map { it.value.lowercase(java.util.Locale.forLanguageTag("tr")) }
            .filter { it.foldedWords().firstOrNull()?.startsWith(stem) == true }
            .minBy(String::length)
}
