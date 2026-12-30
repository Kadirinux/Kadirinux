package com.kadirinux.notdefteri.core.audio

data class FrameRange(val start: Int, val end: Int) {
    val length: Int get() = end - start
}

/** Enerji tabanlı konuşma algılama. Eşik, yerel gürültü tabanına göre uyarlanır. */
object VoiceActivityDetector {
    private const val FLOOR_WINDOW_FRAMES = 1_000
    private const val ENTER_DB = 9f
    private const val EXIT_DB = 5f
    private const val MIN_SPEECH_DB = 22f
    private const val MIN_SPEECH_FRAMES = 20
    private const val HANGOVER_FRAMES = 30

    fun detect(energyDb: FloatArray): List<FrameRange> {
        val floors = noiseFloors(energyDb)
        val ranges = mutableListOf<FrameRange>()
        var start = -1
        var lastSpeech = 0
        energyDb.forEachIndexed { frame, energy ->
            val floor = floors[frame / FLOOR_WINDOW_FRAMES]
            // Giriş eşiği çıkıştan yüksektir (histerezis); sınırdaki kareler sürekli aç-kapa yapmaz.
            val threshold = maxOf(floor + if (start < 0) ENTER_DB else EXIT_DB, MIN_SPEECH_DB)
            if (energy >= threshold) {
                if (start < 0) start = frame
                lastSpeech = frame
            } else if (start >= 0 && frame - lastSpeech > HANGOVER_FRAMES) {
                addIfLongEnough(ranges, start, lastSpeech + 1)
                start = -1
            }
        }
        if (start >= 0) addIfLongEnough(ranges, start, lastSpeech + 1)
        return ranges
    }

    /** Her 10 saniyelik pencere için en sessiz %10'luk dilim gürültü tabanı sayılır. */
    private fun noiseFloors(energyDb: FloatArray): FloatArray {
        if (energyDb.isEmpty()) return FloatArray(0)
        val sorted = energyDb.sortedArray()
        val globalFloor = sorted[sorted.size / 10]
        val peak = sorted[(sorted.size * 95 / 100).coerceAtMost(sorted.size - 1)]
        return FloatArray((energyDb.size - 1) / FLOOR_WINDOW_FRAMES + 1) { window ->
            val from = window * FLOOR_WINDOW_FRAMES
            val slice = energyDb.copyOfRange(from, minOf(from + FLOOR_WINDOW_FRAMES, energyDb.size)).sortedArray()
            // Pencere baştan sona konuşmaysa yerel taban yanıltıcıdır; genel tabana ve tepe değere göre sınırlanır.
            minOf(slice[slice.size / 10], globalFloor + 10f, peak - 14f)
        }
    }

    private fun addIfLongEnough(ranges: MutableList<FrameRange>, start: Int, end: Int) {
        if (end - start >= MIN_SPEECH_FRAMES) ranges += FrameRange(start, end)
    }
}
