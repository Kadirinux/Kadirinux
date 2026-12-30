package com.kadirinux.notdefteri.core.audio

import java.nio.ByteBuffer
import java.nio.ByteOrder

/** Ham PCM kayıtlar için 44 baytlık WAV başlığı. Kayıt süresi baştan bilinmediğinden okurken üretilir. */
object WavHeader {
    const val SIZE = 44

    fun create(pcmBytes: Long, sampleRate: Int = FeatureExtractor.SAMPLE_RATE): ByteArray {
        val dataSize = pcmBytes.coerceAtMost(Int.MAX_VALUE - SIZE.toLong()).toInt()
        return ByteBuffer.allocate(SIZE).order(ByteOrder.LITTLE_ENDIAN).apply {
            put("RIFF".toByteArray()).putInt(dataSize + SIZE - 8).put("WAVE".toByteArray())
            put("fmt ".toByteArray()).putInt(16).putShort(1).putShort(1)
            putInt(sampleRate).putInt(sampleRate * 2).putShort(2).putShort(16)
            put("data".toByteArray()).putInt(dataSize)
        }.array()
    }
}
