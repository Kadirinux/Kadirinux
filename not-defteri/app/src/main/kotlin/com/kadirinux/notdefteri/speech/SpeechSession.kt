package com.kadirinux.notdefteri.speech

import com.kadirinux.notdefteri.core.audio.FeatureExtractor
import com.kadirinux.notdefteri.core.audio.NoiseSuppressor
import com.kadirinux.notdefteri.core.audio.RecognizedWord
import com.kadirinux.notdefteri.core.audio.SpeakerDiarizer
import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.audio.TranscriptBuilder
import com.kadirinux.notdefteri.core.audio.VoskResultParser
import org.vosk.Model
import org.vosk.Recognizer
import java.io.Closeable

/**
 * Tek geçişte hem yazıya döker hem konuşmacı özelliklerini toplar. Canlı kayıt ve sonradan işleme
 * aynı sınıfı kullanır. İş parçacığı güvenli değildir; tek bir coroutine'den kullanılmalıdır.
 */
class SpeechSession(model: Model, private val suppressNoiseForRecognition: Boolean) : Closeable {
    private val recognizer = Recognizer(model, FeatureExtractor.SAMPLE_RATE.toFloat()).apply { setWords(true) }
    private val suppressor = NoiseSuppressor()
    private val features = FeatureExtractor()
    private val words = mutableListOf<RecognizedWord>()

    val recognizedText: String get() = words.joinToString(" ") { it.word }

    /** @return henüz kesinleşmemiş geçici metin. */
    fun accept(samples: ShortArray): String {
        // Konuşmacı ayrımı her zaman temizlenmiş sesle yapılır. Tanıma modeli ise ham sesle eğitildiği için
        // gürültü bastırma tanımada yalnızca kullanıcı isterse uygulanır.
        val cleaned = suppressor.process(samples)
        features.accept(cleaned)
        val input = if (suppressNoiseForRecognition) cleaned else samples
        if (input.isEmpty()) return ""
        return if (recognizer.acceptWaveForm(input, input.size)) {
            words += VoskResultParser.words(recognizer.result)
            ""
        } else {
            VoskResultParser.partial(recognizer.partialResult)
        }
    }

    fun finish(speakerCount: Int?, targetMarksMs: List<Long> = emptyList()): Transcript {
        words += VoskResultParser.words(recognizer.finalResult)
        val speakers = SpeakerDiarizer().diarize(features.finish(), speakerCount)
        val target = TranscriptBuilder.targetFromMarks(targetMarksMs, speakers)
        val transcript = TranscriptBuilder.build(words, speakers)
        // Hedefin hiç tanınmış sözü yoksa süzmek boş ekran gösterirdi.
        return transcript.copy(targetSpeaker = target?.takeIf { it in transcript.speakers })
    }

    override fun close() = recognizer.close()
}
