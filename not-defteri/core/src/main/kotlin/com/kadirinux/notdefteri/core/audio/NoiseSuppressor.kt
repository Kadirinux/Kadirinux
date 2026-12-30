package com.kadirinux.notdefteri.core.audio

import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.max
import kotlin.math.sqrt

/**
 * Akış halinde çalışan spektral çıkarma. Sabit arka plan gürültüsünü (klima, uğultu) bastırır.
 * Aynı anda konuşan ikinci bir kişiyi ayıramaz; bu, ileri sürümde bir ses ayırma modeli gerektirir.
 * Çıkış, girişe göre [LATENCY] örnek gecikir.
 */
class NoiseSuppressor {
    private val fft = Fft(FRAME)
    // Karekök Hann penceresi: analiz ve sentezde birer kez uygulanınca %50 örtüşmede toplam 1 olur.
    private val window = FloatArray(FRAME) { sqrt(0.5 * (1 - cos(2 * PI * it / FRAME))).toFloat() }
    private val input = FloatArray(FRAME)
    private val overlap = FloatArray(HOP)
    private val noise = FloatArray(BINS)
    private val gains = FloatArray(BINS) { 1f }
    private val real = FloatArray(FRAME)
    private val imaginary = FloatArray(FRAME)
    private var pending = 0
    private var frameCount = 0

    fun process(samples: ShortArray, length: Int = samples.size): ShortArray {
        val output = ShortArray((pending + length) / HOP * HOP)
        var outputOffset = 0
        for (index in 0 until length) {
            input[HOP + pending] = samples[index].toFloat()
            pending++
            if (pending == HOP) {
                processFrame(output, outputOffset)
                outputOffset += HOP
                pending = 0
            }
        }
        return output
    }

    private fun processFrame(output: ShortArray, offset: Int) {
        for (index in 0 until FRAME) {
            real[index] = input[index] * window[index]
            imaginary[index] = 0f
        }
        fft.forward(real, imaginary)
        for (bin in 0 until BINS) {
            val magnitude = sqrt(real[bin] * real[bin] + imaginary[bin] * imaginary[bin])
            updateNoise(bin, magnitude)
            val target = max(GAIN_FLOOR, 1f - OVER_SUBTRACTION * noise[bin] / max(magnitude, 1e-3f))
            // Kazancı zamanda yumuşatmak "müzikal gürültü" denilen cıvıltıyı azaltır.
            gains[bin] = 0.6f * gains[bin] + 0.4f * target
            applyGain(bin, gains[bin])
        }
        frameCount++
        fft.inverse(real, imaginary)
        for (index in 0 until HOP) {
            val sample = overlap[index] + real[index] * window[index]
            output[offset + index] = sample.toInt().coerceIn(Short.MIN_VALUE.toInt(), Short.MAX_VALUE.toInt()).toShort()
            overlap[index] = real[HOP + index] * window[HOP + index]
        }
        input.copyInto(input, 0, HOP, FRAME)
    }

    /** Gürültü tabanı aşağı doğru hızlı, yukarı doğru yavaş izlenir; böylece konuşma gürültü sayılmaz. */
    private fun updateNoise(bin: Int, magnitude: Float) {
        noise[bin] = when {
            frameCount < WARMUP_FRAMES -> (noise[bin] * frameCount + magnitude) / (frameCount + 1)
            magnitude < noise[bin] -> 0.9f * noise[bin] + 0.1f * magnitude
            else -> noise[bin] * NOISE_RISE
        }
    }

    private fun applyGain(bin: Int, gain: Float) {
        real[bin] *= gain
        imaginary[bin] *= gain
        if (bin in 1 until FRAME / 2) {
            real[FRAME - bin] *= gain
            imaginary[FRAME - bin] *= gain
        }
    }

    companion object {
        private const val FRAME = 512
        private const val HOP = FRAME / 2
        private const val BINS = FRAME / 2 + 1
        private const val WARMUP_FRAMES = 12
        private const val NOISE_RISE = 1.003f
        private const val OVER_SUBTRACTION = 1.4f
        private const val GAIN_FLOOR = 0.12f
        const val LATENCY = HOP
    }
}
