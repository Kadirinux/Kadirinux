package com.kadirinux.notdefteri.core.ai

import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.core.text.foldedWords
import com.kadirinux.notdefteri.core.text.sentences
import kotlin.math.ceil

/** Çıkarımsal özet: metne yeni bir şey eklemez, yalnızca en bilgilendirici cümleleri seçer. */
object Summarizer {
    private const val MIN_SENTENCES = 3
    private const val LEAD_BONUS = 1.15

    /** Özetlemeye yetecek metin yoksa boş liste döner. */
    fun summarize(text: String, maxSentences: Int = 4): List<String> {
        val sentences = text.sentences().map(::withoutListPrefix).filter { it.foldedWords().size >= 3 }
        if (sentences.size < MIN_SENTENCES) return emptyList()
        val target = ceil(sentences.size * 0.3).toInt().coerceIn(1, maxSentences)

        val stems = sentences.map { sentence -> sentence.foldedWords().filterNot(StopWords::contains).map(::stem) }
        val frequency = stems.flatten().groupingBy { it }.eachCount()
        val scores = stems.mapIndexed { index, words ->
            if (words.isEmpty()) 0.0
            // Uzunluğun kareköküne bölmek hem çok uzun hem çok kısa cümlenin kayrılmasını engeller.
            else words.toSet().sumOf { frequency.getValue(it) - 1.0 } / Math.sqrt(words.size.toDouble()) *
                (if (index == 0) LEAD_BONUS else 1.0)
        }

        val selected = mutableListOf<Int>()
        for (candidate in sentences.indices.sortedByDescending { scores[it] }) {
            if (selected.size == target) break
            if (selected.none { overlap(stems[it].toSet(), stems[candidate].toSet()) > 0.6 }) selected += candidate
        }
        return selected.sorted().map { sentences[it] }
    }

    private fun withoutListPrefix(sentence: String): String =
        RichText.LINE_PREFIXES.fold(sentence) { value, prefix -> value.removePrefix(prefix) }.trim()

    private fun overlap(first: Set<String>, second: Set<String>): Double {
        if (first.isEmpty() || second.isEmpty()) return 0.0
        return first.intersect(second).size.toDouble() / minOf(first.size, second.size)
    }
}

/** Türkçe sondan eklemeli olduğu için ilk 5 harf, sözlüksüz ama işe yarar bir kök yaklaşımıdır. */
internal fun stem(word: String): String = word.take(5)

internal object StopWords {
    private val WORDS = (
        "ve veya ile ama fakat ancak cunku icin gibi kadar daha cok az en bir bu su o da de ki mi mu ne " +
            "her hic sey olan olarak oldu olur var yok ben sen biz siz onlar ya ise hem sonra once gore bile artik " +
            "the a an and or but of to in on at for with is are was were be been it this that these those i you " +
            "he she we they my your our as by from not no do does did so if then than there will would can could " +
            "bugun yarin dun saat today tomorrow olacak etmek yapmak edilen iki uc"
        ).split(' ').toSet()

    operator fun contains(word: String): Boolean = word in WORDS || word.length < 3
}
