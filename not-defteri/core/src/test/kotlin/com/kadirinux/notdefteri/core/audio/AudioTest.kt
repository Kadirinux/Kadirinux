package com.kadirinux.notdefteri.core.audio

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.exp
import kotlin.math.sin
import kotlin.math.sqrt
import kotlin.random.Random

class AudioTest {
    private val rate = FeatureExtractor.SAMPLE_RATE

    /** Formant yapısı ve perdesi farklı sentetik ses: gerçek konuşmanın kaba ama tekrarlanabilir bir benzeri. */
    private fun voice(seconds: Double, pitch: Double, formants: List<Double>, seed: Int): FloatArray {
        val random = Random(seed)
        var phase = 0.0
        return FloatArray((seconds * rate).toInt()) { index ->
            val time = index.toDouble() / rate
            val vibrato = pitch * (1 + 0.05 * sin(2 * PI * 3 * time + seed))
            phase += 2 * PI * vibrato / rate
            var sample = 0.0
            for (harmonic in 1..30) {
                val frequency = harmonic * pitch
                if (frequency > 7000) break
                // Formantların hafifçe gezinmesi değişen ünlüleri taklit eder.
                val gain = formants.sumOf { f ->
                    val center = f * (1 + 0.08 * sin(2 * PI * 1.7 * time + f))
                    exp(-((frequency - center) / 150).let { it * it })
                } + 0.02
                sample += gain * sin(harmonic * phase)
            }
            val syllable = 0.6 + 0.4 * abs(sin(PI * 4 * time))
            (sample * syllable * 2500 + random.nextDouble(-30.0, 30.0)).toFloat()
        }
    }

    private fun man(seconds: Double, seed: Int) = voice(seconds, 115.0, listOf(500.0, 1200.0, 2400.0), seed)
    private fun woman(seconds: Double, seed: Int) = voice(seconds, 215.0, listOf(700.0, 1700.0, 2900.0), seed)
    private fun silence(seconds: Double) = FloatArray((seconds * rate).toInt()) { Random(it).nextInt(-20, 20).toFloat() }

    private fun join(vararg parts: FloatArray, noise: Int = 0): ShortArray {
        val random = Random(7)
        return parts.flatMap { it.asList() }
            .map { (it + if (noise > 0) random.nextInt(-noise, noise) else 0).toInt().coerceIn(-32768, 32767).toShort() }
            .toShortArray()
    }

    private fun diarize(samples: ShortArray, count: Int? = null): List<SpeakerSegment> =
        SpeakerDiarizer().diarize(FeatureExtractor().apply { accept(samples) }.finish(), count)

    private fun speakerAt(segments: List<SpeakerSegment>, ms: Long) = segments.single { ms in it.startMs until it.endMs }.speaker

    @Test fun should_separateTwoSpeakers() {
        val segments = diarize(join(man(6.0, 1), silence(1.0), woman(6.0, 2), silence(1.0), man(5.0, 3)))
        assertEquals(setOf(0, 1), segments.map { it.speaker }.toSet())
        assertEquals(0, speakerAt(segments, 3_000))
        assertEquals(1, speakerAt(segments, 10_000))
        assertEquals(0, speakerAt(segments, 17_000))
    }

    @Test fun should_separateSpeakers_when_backgroundIsNoisy() {
        val segments = diarize(join(man(6.0, 1), silence(1.0), woman(6.0, 2), silence(1.0), man(5.0, 3), noise = 700))
        assertEquals(speakerAt(segments, 3_000), speakerAt(segments, 17_000))
        assertTrue(speakerAt(segments, 3_000) != speakerAt(segments, 10_000))
    }

    @Test fun should_keepSingleSpeaker_when_countIsOneOrVoiceIsSame() {
        assertEquals(setOf(0), diarize(join(man(5.0, 1), silence(1.0), man(5.0, 2)), 1).map { it.speaker }.toSet())
    }

    @Test fun should_returnNothing_when_silent() = assertTrue(diarize(join(silence(3.0))).isEmpty())

    @Test fun should_measurePitch() {
        val features = FeatureExtractor().apply { accept(join(man(1.0, 1))) }.finish()
        val voiced = features.pitchHz.filter { it > 0 }.sorted()
        assertEquals(115f, voiced[voiced.size / 2], 8f)
    }

    @Test fun should_reduceNoiseButKeepSpeech() {
        val noisy = join(silence(2.0), man(2.0, 1), noise = 800)
        val clean = NoiseSuppressor().process(noisy)
        fun rms(data: ShortArray, from: Double, to: Double) =
            sqrt(data.slice((from * rate).toInt() until (to * rate).toInt()).sumOf { (it * it).toDouble() } / ((to - from) * rate))
        assertTrue(rms(clean, 1.0, 1.9) < rms(noisy, 1.0, 1.9) * 0.45)
        assertTrue(rms(clean, 2.3, 3.8) > rms(noisy, 2.3, 3.8) * 0.6)
    }

    @Test fun should_beConsistent_when_audioArrivesInSmallBlocks() {
        val samples = join(man(1.0, 1))
        val whole = NoiseSuppressor().process(samples).toList()
        val suppressor = NoiseSuppressor()
        val blocks = samples.toList().chunked(777).flatMap { suppressor.process(it.toShortArray()).toList() }
        assertEquals(whole, blocks)
    }

    @Test fun should_assignWordsToSpeakers() {
        val speakers = listOf(SpeakerSegment(0, 1000, 0), SpeakerSegment(1200, 3000, 1))
        val words = listOf(RecognizedWord("merhaba", 100, 600), RecognizedWord("evet", 1300, 1600), RecognizedWord("tamam", 1700, 2000))
        val transcript = TranscriptBuilder.build(words, speakers)
        assertEquals(listOf("merhaba", "evet tamam"), transcript.segments.map { it.text })
        assertEquals("evet tamam", transcript.copy(targetSpeaker = 1).plainText())
    }

    @Test fun should_findTarget_when_userMarksDuringRecording() {
        val speakers = listOf(SpeakerSegment(0, 5000, 0), SpeakerSegment(5200, 9000, 1))
        assertEquals(1, TranscriptBuilder.targetFromMarks(listOf(7_000), speakers))
        assertNull(TranscriptBuilder.targetFromMarks(emptyList(), speakers))
    }

    @Test fun should_parseVoskJson() {
        val json = """{"result":[{"conf":1.0,"end":0.6,"start":0.1,"word":"merhaba"},{"conf":1,"end":1,"start":0.7,"word":"[unk]"}],"text":"merhaba"}"""
        assertEquals(listOf(RecognizedWord("merhaba", 100, 600)), VoskResultParser.words(json))
        assertEquals("mer", VoskResultParser.partial("""{"partial":"mer"}"""))
    }
}
