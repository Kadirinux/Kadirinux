package com.kadirinux.notdefteri.speech

import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.audio.VoskResultParser
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.data.settings.SpeechLanguage
import com.kadirinux.notdefteri.domain.model.Attachment
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.transformWhile
import kotlinx.coroutines.withContext
import org.vosk.Recognizer
import java.nio.ByteBuffer
import java.nio.ByteOrder
import javax.inject.Inject

class Transcriber @Inject constructor(
    private val models: SpeechModels,
    private val files: AttachmentStore,
    private val settings: SettingsRepository,
    private val microphone: Microphone,
) {
    /** Kayıtlı sesi baştan işler (farklı dil ya da konuşmacı sayısıyla yeniden denemek için). */
    suspend fun transcribe(
        attachment: Attachment,
        language: SpeechLanguage,
        speakerCount: Int?,
        onProgress: (Float) -> Unit,
    ): Transcript = withContext(Dispatchers.Default) {
        val model = models.load(language)
        SpeechSession(model, settings.current().isNoiseSuppressionEnabled).use { session ->
            files.reader(attachment.storedName).use { reader ->
                val buffer = ByteArray(BLOCK_BYTES)
                var position = 0L
                while (true) {
                    ensureActive()
                    val count = reader.readAt(position, buffer, 0, buffer.size)
                    if (count <= 0) break
                    session.accept(buffer.toShorts(count))
                    position += count
                    onProgress(position.toFloat() / reader.length)
                }
            }
            session.finish(speakerCount)
        }
    }

    sealed interface Dictation {
        data class Partial(val text: String) : Dictation
        data class Final(val text: String) : Dictation
    }

    /** Tek bir sesli komutu dinler; konuşma bitince [Dictation.Final] verip kapanır. */
    fun dictate(): Flow<Dictation> = flow {
        val model = models.load(models.preferredLanguage())
        Recognizer(model, SAMPLE_RATE).use { recognizer ->
            var samplesHeard = 0L
            val results = microphone.stream().transformWhile { samples ->
                samplesHeard += samples.size
                if (recognizer.acceptWaveForm(samples, samples.size)) {
                    val text = VoskResultParser.text(recognizer.result)
                    if (text.isNotBlank()) {
                        emit(Dictation.Final(text))
                        return@transformWhile false
                    }
                } else {
                    emit(Dictation.Partial(VoskResultParser.partial(recognizer.partialResult)))
                }
                val isTimedOut = samplesHeard > MAX_DICTATION_SECONDS * SAMPLE_RATE
                if (isTimedOut) emit(Dictation.Final(VoskResultParser.text(recognizer.finalResult)))
                !isTimedOut
            }
            results.collect { emit(it) }
        }
    }.flowOn(Dispatchers.Default)

    private fun ByteArray.toShorts(count: Int): ShortArray =
        ShortArray(count / 2).also { ByteBuffer.wrap(this, 0, count).order(ByteOrder.LITTLE_ENDIAN).asShortBuffer().get(it) }

    private companion object {
        const val SAMPLE_RATE = 16_000f
        const val BLOCK_BYTES = 32_000
        const val MAX_DICTATION_SECONDS = 20
    }
}
