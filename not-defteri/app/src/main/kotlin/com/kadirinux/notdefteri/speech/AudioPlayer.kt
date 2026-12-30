package com.kadirinux.notdefteri.speech

import android.media.AudioAttributes
import android.media.MediaDataSource
import android.media.MediaPlayer
import com.kadirinux.notdefteri.core.audio.WavHeader
import com.kadirinux.notdefteri.core.security.EncryptedFileReader
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.domain.model.Attachment
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import javax.inject.Inject

data class PlaybackState(val attachmentId: Long? = null, val isPlaying: Boolean = false, val positionMs: Long = 0)

/** Şifreli kaydı diske çözülmüş kopya yazmadan oynatır. */
class AudioPlayer @Inject constructor(private val files: AttachmentStore) {
    private val mutableState = MutableStateFlow(PlaybackState())
    val state: StateFlow<PlaybackState> = mutableState.asStateFlow()
    private var player: MediaPlayer? = null
    private var ticker: Job? = null
    private var stopAtMs: Long? = null

    fun toggle(attachment: Attachment, scope: CoroutineScope) {
        val current = player
        when {
            current == null || mutableState.value.attachmentId != attachment.id -> play(attachment, scope)
            current.isPlaying -> {
                current.pause()
                publish()
            }
            else -> {
                stopAtMs = null
                current.start()
                publish()
            }
        }
    }

    /** [untilMs] verilirse yalnızca o bölümü çalar (ör. bir konuşmacının örneği). */
    fun play(attachment: Attachment, scope: CoroutineScope, fromMs: Long = 0, untilMs: Long? = null) {
        release()
        stopAtMs = untilMs
        player = MediaPlayer().apply {
            setAudioAttributes(
                AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA)
                    .setContentType(AudioAttributes.CONTENT_TYPE_SPEECH).build(),
            )
            setDataSource(EncryptedWavSource(files.reader(attachment.storedName)))
            setOnCompletionListener { publish() }
            prepare()
            if (fromMs > 0) seekTo(fromMs, MediaPlayer.SEEK_CLOSEST)
            start()
        }
        mutableState.value = PlaybackState(attachment.id, isPlaying = true, positionMs = fromMs)
        ticker = scope.launch {
            while (isActive) {
                delay(TICK_MS)
                val current = player ?: break
                if (stopAtMs?.let { current.currentPosition >= it } == true) {
                    current.pause()
                    stopAtMs = null
                }
                publish()
            }
        }
    }

    fun seekTo(positionMs: Long) {
        stopAtMs = null
        player?.seekTo(positionMs, MediaPlayer.SEEK_CLOSEST)
        publish()
    }

    fun release() {
        ticker?.cancel()
        player?.release()
        player = null
        mutableState.value = PlaybackState()
    }

    private fun publish() {
        val current = player ?: return
        mutableState.value = mutableState.value.copy(isPlaying = current.isPlaying, positionMs = current.currentPosition.toLong())
    }

    /** Ham PCM'in önüne WAV başlığı ekleyerek oynatıcıya sunar. */
    private class EncryptedWavSource(private val reader: EncryptedFileReader) : MediaDataSource() {
        private val header = WavHeader.create(reader.length)

        override fun getSize(): Long = reader.length + header.size

        override fun readAt(position: Long, buffer: ByteArray, offset: Int, size: Int): Int {
            if (size == 0) return 0
            if (position < header.size) {
                val count = minOf(size, header.size - position.toInt())
                header.copyInto(buffer, offset, position.toInt(), position.toInt() + count)
                return count
            }
            return reader.readAt(position - header.size, buffer, offset, size)
        }

        override fun close() = reader.close()
    }

    private companion object {
        const val TICK_MS = 200L
    }
}
