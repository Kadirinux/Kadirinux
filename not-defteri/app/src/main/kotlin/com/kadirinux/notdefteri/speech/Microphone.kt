package com.kadirinux.notdefteri.speech

import android.annotation.SuppressLint
import android.media.AudioFormat
import android.media.AudioRecord
import android.media.MediaRecorder
import com.kadirinux.notdefteri.core.audio.FeatureExtractor
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.isActive
import java.io.IOException
import javax.inject.Inject

/** Mikrofonu 16 kHz mono PCM akışı olarak sunar. Çağıran, mikrofon iznini önceden almış olmalıdır. */
class Microphone @Inject constructor() {
    @SuppressLint("MissingPermission")
    fun stream(): Flow<ShortArray> = flow {
        val minBytes = AudioRecord.getMinBufferSize(SAMPLE_RATE, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT)
        // VOICE_RECOGNITION: cihazın otomatik kazanç ayarı kapalıdır, konuşmacı ayrımı için daha tutarlıdır.
        val recorder = AudioRecord(
            MediaRecorder.AudioSource.VOICE_RECOGNITION,
            SAMPLE_RATE,
            AudioFormat.CHANNEL_IN_MONO,
            AudioFormat.ENCODING_PCM_16BIT,
            maxOf(minBytes, BLOCK_SAMPLES * 2 * 8),
        )
        try {
            if (recorder.state != AudioRecord.STATE_INITIALIZED) throw IOException("Mikrofon açılamadı")
            recorder.startRecording()
            val block = ShortArray(BLOCK_SAMPLES)
            while (currentCoroutineContext().isActive) {
                val count = recorder.read(block, 0, block.size)
                if (count < 0) throw IOException("Mikrofon okunamadı: $count")
                if (count > 0) emit(block.copyOf(count))
            }
        } finally {
            recorder.release()
        }
    }.flowOn(Dispatchers.IO)

    private companion object {
        const val SAMPLE_RATE = FeatureExtractor.SAMPLE_RATE
        const val BLOCK_SAMPLES = 1_600 // 100 ms
    }
}
