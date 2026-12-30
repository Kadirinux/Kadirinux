package com.kadirinux.notdefteri.core.audio

import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json

@Serializable
data class RecognizedWord(val word: String, val startMs: Long, val endMs: Long)

@Serializable
data class TranscriptSegment(val speaker: Int, val startMs: Long, val endMs: Long, val text: String)

/** Bir ses kaydının yazıya dökülmüş ve konuşmacılara ayrılmış hali. */
@Serializable
data class Transcript(
    val segments: List<TranscriptSegment>,
    val targetSpeaker: Int? = null,
    val speakerNames: Map<Int, String> = emptyMap(),
) {
    val speakers: List<Int> get() = segments.map { it.speaker }.distinct().sorted()

    fun visibleSegments(): List<TranscriptSegment> =
        if (targetSpeaker == null) segments else segments.filter { it.speaker == targetSpeaker }

    fun plainText(): String = visibleSegments().joinToString("\n") { it.text }

    fun talkTimeMs(speaker: Int): Long = segments.filter { it.speaker == speaker }.sumOf { it.endMs - it.startMs }
}

object TranscriptBuilder {
    private const val PARAGRAPH_GAP_MS = 1_500L

    /** Zaman damgalı sözcükleri konuşmacı bölümleriyle eşleyip paragraflara ayırır. */
    fun build(words: List<RecognizedWord>, speakers: List<SpeakerSegment>): Transcript {
        val segments = mutableListOf<TranscriptSegment>()
        for (word in words) {
            val speaker = speakerOf(word, speakers)
            val last = segments.lastOrNull()
            if (last != null && last.speaker == speaker && word.startMs - last.endMs < PARAGRAPH_GAP_MS) {
                segments[segments.lastIndex] = last.copy(endMs = word.endMs, text = "${last.text} ${word.word}")
            } else {
                segments += TranscriptSegment(speaker, word.startMs, word.endMs, word.word)
            }
        }
        return Transcript(segments)
    }

    private fun speakerOf(word: RecognizedWord, speakers: List<SpeakerSegment>): Int {
        if (speakers.isEmpty()) return 0
        val overlapping = speakers.maxBy { minOf(it.endMs, word.endMs) - maxOf(it.startMs, word.startMs) }
        // Hiç örtüşme yoksa maxBy zaten en yakın bölümü verir (en küçük negatif boşluk).
        return overlapping.speaker
    }

    /**
     * Kayıt sırasında "hedef şu an konuşuyor" diye işaretlenen anlardan hedef konuşmacıyı bulur.
     * İşaret, kişi konuşmaya başladıktan biraz sonra basıldığı için geriye dönük pencereye bakılır.
     */
    fun targetFromMarks(marksMs: List<Long>, speakers: List<SpeakerSegment>): Int? {
        if (marksMs.isEmpty() || speakers.isEmpty()) return null
        val votes = mutableMapOf<Int, Long>()
        for (mark in marksMs) {
            for (segment in speakers) {
                val overlap = minOf(segment.endMs, mark + MARK_AFTER_MS) - maxOf(segment.startMs, mark - MARK_BEFORE_MS)
                if (overlap > 0) votes.merge(segment.speaker, overlap, Long::plus)
            }
        }
        return votes.maxByOrNull { it.value }?.key
    }

    private const val MARK_BEFORE_MS = 2_000L
    private const val MARK_AFTER_MS = 500L
}

/** Vosk'un JSON çıktısını okur. */
object VoskResultParser {
    @Serializable
    private data class VoskWord(val word: String, val start: Double, val end: Double)

    @Serializable
    private data class VoskResult(val result: List<VoskWord> = emptyList(), val text: String = "", val partial: String = "")

    private val json = Json { ignoreUnknownKeys = true }

    fun words(resultJson: String): List<RecognizedWord> = json.decodeFromString<VoskResult>(resultJson).result
        .filter { it.word != "[unk]" }
        .map { RecognizedWord(it.word, (it.start * 1000).toLong(), (it.end * 1000).toLong()) }

    fun partial(resultJson: String): String = json.decodeFromString<VoskResult>(resultJson).partial

    fun text(resultJson: String): String = json.decodeFromString<VoskResult>(resultJson).text
}
