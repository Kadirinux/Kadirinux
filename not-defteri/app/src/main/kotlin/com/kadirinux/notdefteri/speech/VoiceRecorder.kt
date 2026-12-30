package com.kadirinux.notdefteri.speech

import android.content.Context
import android.util.Log
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.NonCancellable
import kotlinx.coroutines.async
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.takeWhile
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.withContext
import java.io.IOException
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.text.DateFormat
import java.util.Date
import javax.inject.Inject
import javax.inject.Singleton
import kotlin.math.log10
import kotlin.math.sqrt

sealed interface RecordingState {
    data object Idle : RecordingState

    data class Active(
        val noteId: Long,
        val elapsedMs: Long = 0,
        /** 0..1 arası ses düzeyi. */
        val level: Float = 0f,
        val isPaused: Boolean = false,
        val text: String = "",
        val partial: String = "",
        val targetMarks: List<Long> = emptyList(),
        /** Kayıt bitti, konuşmacılar ayrıştırılıyor. */
        val isProcessing: Boolean = false,
    ) : RecordingState

    data class Finished(val noteId: Long, val attachmentId: Long) : RecordingState
    data object Failed : RecordingState
}

/** Kaydı şifreli dosyaya yazar ve aynı anda yazıya döker. Durumu ekran ile servis arasında paylaşır. */
@Singleton
class VoiceRecorder @Inject constructor(
    @param:ApplicationContext private val context: Context,
    private val microphone: Microphone,
    private val models: SpeechModels,
    private val files: AttachmentStore,
    private val attachments: AttachmentRepository,
    private val settings: SettingsRepository,
) {
    private val mutableState = MutableStateFlow<RecordingState>(RecordingState.Idle)
    val state: StateFlow<RecordingState> = mutableState.asStateFlow()

    @Volatile private var isStopRequested = false

    fun togglePause() = updateActive { it.copy(isPaused = !it.isPaused) }

    /** "Hedef konuşmacı şu an konuşuyor" işareti. */
    fun markTarget() = updateActive { it.copy(targetMarks = it.targetMarks + it.elapsedMs) }

    fun stop() {
        isStopRequested = true
    }

    /** Sonuç ekranda ele alındıktan sonra durumu sıfırlar. */
    fun consumeResult() = mutableState.update { if (it is RecordingState.Active) it else RecordingState.Idle }

    suspend fun record(noteId: Long) {
        isStopRequested = false
        mutableState.value = RecordingState.Active(noteId)
        val storedName = files.newName()
        try {
            val transcript = captureAndTranscribe(storedName)
            val durationMs = (mutableState.value as? RecordingState.Active)?.elapsedMs ?: 0
            // Servis bu sırada durdurulsa bile kayıt kaybolmamalı.
            val attachmentId = withContext(NonCancellable) { save(noteId, storedName, durationMs, transcript) }
            mutableState.value = RecordingState.Finished(noteId, attachmentId)
        } catch (error: CancellationException) {
            mutableState.value = RecordingState.Idle
            throw error
        } catch (error: Exception) {
            Log.e(TAG, "Ses kaydı tamamlanamadı", error)
            files.delete(storedName)
            mutableState.value = RecordingState.Failed
        }
    }

    private suspend fun captureAndTranscribe(storedName: String): Transcript? = coroutineScope {
        // Model yüklenirken gelen ses kuyrukta bekler; kaydın başı kaybolmaz.
        val queue = Channel<ShortArray>(Channel.UNLIMITED)
        val transcription = async { transcribe(queue) }
        try {
            files.output(storedName).use { output ->
                microphone.stream().takeWhile { !isStopRequested }.collect { samples ->
                    val active = mutableState.value as? RecordingState.Active ?: return@collect
                    if (active.isPaused) return@collect
                    output.write(samples.toBytes())
                    queue.trySend(samples)
                    updateActive {
                        it.copy(elapsedMs = it.elapsedMs + samples.size * 1000L / SAMPLE_RATE, level = level(samples))
                    }
                }
            }
        } finally {
            queue.close()
        }
        updateActive { it.copy(isProcessing = true, level = 0f) }
        transcription.await()
    }

    /** Tanıma başarısız olursa null döner: ses kaydı her durumda saklanmalıdır. */
    private suspend fun transcribe(queue: Channel<ShortArray>): Transcript? = try {
        val model = models.load(models.preferredLanguage())
        SpeechSession(model, settings.current().isNoiseSuppressionEnabled).use { session ->
            for (samples in queue) {
                val partial = session.accept(samples)
                updateActive { it.copy(text = session.recognizedText.takeLast(MAX_LIVE_TEXT), partial = partial) }
            }
            val marks = (mutableState.value as? RecordingState.Active)?.targetMarks.orEmpty()
            session.finish(speakerCount = null, targetMarksMs = marks)
        }
    } catch (error: IOException) {
        Log.e(TAG, "Yazıya dökme başarısız", error)
        null
    }

    private suspend fun save(noteId: Long, storedName: String, durationMs: Long, transcript: Transcript?): Long {
        val date = DateFormat.getDateTimeInstance(DateFormat.SHORT, DateFormat.SHORT).format(Date())
        return attachments.add(
            noteId = noteId,
            kind = AttachmentKind.AUDIO,
            storedName = storedName,
            displayName = context.getString(R.string.recording_name, date),
            mimeType = PCM_MIME_TYPE,
            durationMs = durationMs,
            transcript = transcript,
        )
    }

    private fun updateActive(block: (RecordingState.Active) -> RecordingState.Active) =
        mutableState.update { if (it is RecordingState.Active) block(it) else it }

    private fun level(samples: ShortArray): Float {
        val rms = sqrt(samples.sumOf { (it * it).toDouble() } / samples.size)
        return ((20 * log10(rms + 1) - 20) / 60).toFloat().coerceIn(0f, 1f)
    }

    private fun ShortArray.toBytes(): ByteArray =
        ByteBuffer.allocate(size * 2).order(ByteOrder.LITTLE_ENDIAN).also { it.asShortBuffer().put(this) }.array()

    companion object {
        /** Dosyada ham PCM durur; WAV başlığı oynatırken ve paylaşırken eklenir. */
        const val PCM_MIME_TYPE = "audio/wav"
        private const val TAG = "VoiceRecorder"
        private const val SAMPLE_RATE = 16_000
        private const val MAX_LIVE_TEXT = 1_500
    }
}
