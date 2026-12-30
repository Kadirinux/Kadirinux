package com.kadirinux.notdefteri.core.audio

import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.sin

/** Yerinde çalışan, tabloları önceden hesaplanmış radix-2 FFT. [size] ikinin kuvveti olmalıdır. */
internal class Fft(private val size: Int) {
    private val cosTable = FloatArray(size / 2) { cos(2.0 * PI * it / size).toFloat() }
    private val sinTable = FloatArray(size / 2) { sin(2.0 * PI * it / size).toFloat() }

    init {
        require(size > 1 && size and (size - 1) == 0) { "FFT boyutu ikinin kuvveti olmalı: $size" }
    }

    fun forward(real: FloatArray, imaginary: FloatArray) {
        reorder(real, imaginary)
        var half = 1
        while (half < size) {
            val tableStep = size / (half * 2)
            for (group in 0 until size step half * 2) {
                for (offset in 0 until half) {
                    val cosine = cosTable[offset * tableStep]
                    val sine = -sinTable[offset * tableStep]
                    val low = group + offset
                    val high = low + half
                    val r = real[high] * cosine - imaginary[high] * sine
                    val i = real[high] * sine + imaginary[high] * cosine
                    real[high] = real[low] - r
                    imaginary[high] = imaginary[low] - i
                    real[low] += r
                    imaginary[low] += i
                }
            }
            half *= 2
        }
    }

    fun inverse(real: FloatArray, imaginary: FloatArray) {
        for (index in 0 until size) imaginary[index] = -imaginary[index]
        forward(real, imaginary)
        for (index in 0 until size) {
            real[index] /= size
            imaginary[index] = -imaginary[index] / size
        }
    }

    private fun reorder(real: FloatArray, imaginary: FloatArray) {
        var target = 0
        for (index in 1 until size) {
            var bit = size shr 1
            while (target and bit != 0) {
                target = target xor bit
                bit = bit shr 1
            }
            target = target or bit
            if (index < target) {
                real[index] = real[target].also { real[target] = real[index] }
                imaginary[index] = imaginary[target].also { imaginary[target] = imaginary[index] }
            }
        }
    }
}
