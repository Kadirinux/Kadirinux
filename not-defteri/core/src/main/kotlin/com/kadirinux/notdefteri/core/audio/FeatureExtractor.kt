package com.kadirinux.notdefteri.core.audio

import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.ln
import kotlin.math.log10
import kotlin.math.max
import kotlin.math.pow
import kotlin.math.sqrt

/** 10 ms'lik karelerin özellikleri. Uzun kayıtlarda nesne yükü oluşmasın diye düz dizide tutulur. */
class FrameFeatures internal constructor(
    val count: Int,
    /** Karenin desibel cinsinden enerjisi. */
    val energyDb: FloatArray,
    /** Temel frekans (Hz); sessiz ya da ünsüz karede 0. */
    val pitchHz: FloatArray,
    internal val mfcc: FloatArray,
) {
    internal fun mfccAt(frame: Int, coefficient: Int): Float = mfcc[frame * FeatureExtractor.MFCC_COUNT + coefficient]
}

/** 16 kHz mono sesten akış halinde enerji, MFCC ve perde çıkarır. */
class FeatureExtractor {
    private val fft = Fft(FFT_SIZE)
    private val window = FloatArray(FRAME) { (0.54 - 0.46 * cos(2 * PI * it / (FRAME - 1))).toFloat() }
    private val filters = melFilters()
    private val dct = Array(MFCC_COUNT) { c ->
        FloatArray(MEL_COUNT) { m -> cos(PI * (c + 1) * (m + 0.5) / MEL_COUNT).toFloat() }
    }
    private val buffer = FloatArray(FRAME)
    private var filled = 0
    private val real = FloatArray(FFT_SIZE)
    private val imaginary = FloatArray(FFT_SIZE)
    private val melEnergies = FloatArray(MEL_COUNT)
    // Pencere, uzun gecikmeleri zayıflatır; perde yanlışlıkla yüksek çıkmasın diye etkisi bölünerek giderilir.
    private val windowCorrelation = windowAutocorrelation()
    private val energies = FloatList()
    private val pitches = FloatList()
    private val coefficients = FloatList()

    fun accept(samples: ShortArray, length: Int = samples.size) {
        for (index in 0 until length) {
            buffer[filled++] = samples[index].toFloat()
            if (filled == FRAME) {
                extractFrame()
                buffer.copyInto(buffer, 0, HOP, FRAME)
                filled = FRAME - HOP
            }
        }
    }

    fun finish() = FrameFeatures(energies.size, energies.toArray(), pitches.toArray(), coefficients.toArray())

    private fun extractFrame() {
        var energy = 0.0
        for (sample in buffer) energy += sample * sample
        energies.add((10 * log10(energy / FRAME + 1.0)).toFloat())

        real.fill(0f)
        imaginary.fill(0f)
        var previous = 0f
        for (index in 0 until FRAME) {
            real[index] = (buffer[index] - PRE_EMPHASIS * previous) * window[index]
            previous = buffer[index]
        }
        fft.forward(real, imaginary)
        for (bin in 0 until FFT_SIZE) {
            real[bin] = real[bin] * real[bin] + imaginary[bin] * imaginary[bin]
            imaginary[bin] = 0f
        }
        extractMfcc()
        // Güç spektrumunun ters dönüşümü otokorelasyondur; perde için ikinci bir FFT penceresi gerekmez.
        fft.inverse(real, imaginary)
        pitches.add(pitchFromAutocorrelation())
    }

    private fun extractMfcc() {
        filters.forEachIndexed { index, filter ->
            var sum = 0f
            filter.weights.forEachIndexed { offset, weight -> sum += weight * real[filter.firstBin + offset] }
            melEnergies[index] = ln(sum + 1f)
        }
        for (row in dct) {
            var sum = 0f
            for (index in 0 until MEL_COUNT) sum += row[index] * melEnergies[index]
            coefficients.add(sum)
        }
    }

    private fun pitchFromAutocorrelation(): Float {
        val total = real[0]
        if (total <= 0f) return 0f
        var bestLag = 0
        var best = 0f
        for (lag in MIN_LAG..MAX_LAG) {
            val value = real[lag] / windowCorrelation[lag]
            val isPeak = real[lag] > real[lag - 1] && real[lag] >= real[lag + 1]
            if (isPeak && value > best * OCTAVE_BIAS) {
                best = value
                bestLag = lag
            }
        }
        return if (best / total > VOICING_THRESHOLD) SAMPLE_RATE.toFloat() / bestLag else 0f
    }

    private fun windowAutocorrelation(): FloatArray {
        val total = window.sumOf { (it * it).toDouble() }
        return FloatArray(MAX_LAG + 1) { lag ->
            ((0 until FRAME - lag).sumOf { (window[it] * window[it + lag]).toDouble() } / total).toFloat()
        }
    }

    private class MelFilter(val firstBin: Int, val weights: FloatArray)

    private fun melFilters(): List<MelFilter> {
        fun toMel(hz: Double) = 2595 * log10(1 + hz / 700)
        fun toHz(mel: Double) = 700 * (10.0.pow(mel / 2595) - 1)
        val low = toMel(80.0)
        val high = toMel(7600.0)
        val points = List(MEL_COUNT + 2) { toHz(low + (high - low) * it / (MEL_COUNT + 1)) * FFT_SIZE / SAMPLE_RATE }
        return List(MEL_COUNT) { index ->
            val (left, center, right) = points.subList(index, index + 3)
            val first = left.toInt() + 1
            val last = max(first, right.toInt())
            MelFilter(first, FloatArray(last - first + 1) {
                val bin = (first + it).toDouble()
                val weight = if (bin <= center) (bin - left) / (center - left) else (right - bin) / (right - center)
                weight.coerceAtLeast(0.0).toFloat()
            })
        }
    }

    companion object {
        const val SAMPLE_RATE = 16_000
        const val FRAME_MS = 10
        internal const val MFCC_COUNT = 16
        private const val FRAME = 400
        private const val HOP = 160
        private const val FFT_SIZE = 1024
        private const val MEL_COUNT = 26
        private const val PRE_EMPHASIS = 0.97f
        private const val MIN_LAG = SAMPLE_RATE / 400
        private const val MAX_LAG = SAMPLE_RATE / 70
        private const val VOICING_THRESHOLD = 0.3f
        // Daha uzun gecikmenin (yarı frekans) seçilmesi için belirgin biçimde güçlü olması gerekir.
        private const val OCTAVE_BIAS = 1.05f
    }
}

/** Kutulama yapmayan, büyüyebilen float listesi. */
private class FloatList {
    private var values = FloatArray(4096)
    var size = 0
        private set

    fun add(value: Float) {
        if (size == values.size) values = values.copyOf(size * 2)
        values[size++] = value
    }

    fun toArray(): FloatArray = values.copyOf(size)
}

internal fun FloatArray.normalized(): FloatArray {
    val norm = sqrt(sumOf { (it * it).toDouble() }).toFloat()
    return if (norm == 0f) this else FloatArray(size) { this[it] / norm }
}
