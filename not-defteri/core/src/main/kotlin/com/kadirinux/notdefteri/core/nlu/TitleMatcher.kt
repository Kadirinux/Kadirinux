package com.kadirinux.notdefteri.core.nlu

import com.kadirinux.notdefteri.core.text.foldedWords

/** Komutta söylenen adı mevcut başlıklarla eşler; ses tanıma hatalarına karşı yaklaşık eşleşme yapar. */
object TitleMatcher {
    private const val MIN_SCORE = 0.55

    data class Match<T>(val item: T, val score: Double)

    fun <T> rank(query: String, items: List<T>, titleOf: (T) -> String): List<Match<T>> =
        items.map { Match(it, score(query, titleOf(it))) }
            .filter { it.score >= MIN_SCORE }
            .sortedByDescending { it.score }

    fun score(query: String, title: String): Double {
        val queryWords = query.foldedWords()
        val titleWords = title.foldedWords()
        if (queryWords.isEmpty() || titleWords.isEmpty()) return 0.0
        if (queryWords == titleWords) return 1.0
        val matched = queryWords.sumOf { word -> titleWords.maxOf { similarity(word, it) } } / queryWords.size
        // Uzun başlığın küçük bir bölümü tuttuysa puanı biraz düşür.
        val coverage = queryWords.size.toDouble() / maxOf(queryWords.size, titleWords.size)
        return matched * (0.75 + 0.2 * coverage)
    }

    private fun similarity(first: String, second: String): Double {
        if (first == second) return 1.0
        val shorter = minOf(first.length, second.length)
        // Türkçe ekler sona gelir: "alışverişi" ile "alışveriş" aynı sözcük sayılır.
        if (shorter >= 4 && (first.startsWith(second) || second.startsWith(first))) return 0.95
        val ratio = 1.0 - levenshtein(first, second).toDouble() / maxOf(first.length, second.length)
        return if (ratio >= 0.7) ratio else 0.0
    }

    private fun levenshtein(first: String, second: String): Int {
        var previous = IntArray(second.length + 1) { it }
        for (i in 1..first.length) {
            val current = IntArray(second.length + 1)
            current[0] = i
            for (j in 1..second.length) {
                val cost = if (first[i - 1] == second[j - 1]) 0 else 1
                current[j] = minOf(current[j - 1] + 1, previous[j] + 1, previous[j - 1] + cost)
            }
            previous = current
        }
        return previous[second.length]
    }
}
