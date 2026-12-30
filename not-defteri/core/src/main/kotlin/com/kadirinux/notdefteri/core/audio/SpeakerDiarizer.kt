package com.kadirinux.notdefteri.core.audio

import kotlinx.serialization.Serializable
import kotlin.math.ln
import kotlin.math.sqrt

/** Bir konuşmacının kesintisiz konuştuğu bölüm. Konuşmacı numaraları 0'dan başlar, ilk konuşan 0'dır. */
@Serializable
data class SpeakerSegment(val startMs: Long, val endMs: Long, val speaker: Int)

/**
 * MVP konuşmacı ayrıştırma: VAD -> kısa pencereler -> MFCC + perde istatistikleri -> hiyerarşik kümeleme.
 *
 * İleri sürüm notu: sinir ağı tabanlı gömme (ör. ECAPA-TDNN) ve üst üste konuşma algılama, bu sınıfın
 * [diarize] imzası korunarak eklenebilir.
 */
class SpeakerDiarizer {
    /** @param speakerCount biliniyorsa konuşmacı sayısı; null ise ses özelliklerinden tahmin edilir. */
    fun diarize(features: FrameFeatures, speakerCount: Int? = null): List<SpeakerSegment> {
        val windows = VoiceActivityDetector.detect(features.energyDb).flatMap(::splitIntoWindows)
        if (windows.isEmpty()) return emptyList()
        val labels = if (speakerCount == 1 || windows.size == 1) IntArray(windows.size)
        else cluster(embeddings(features, windows), speakerCount)
        return mergeWindows(windows, smooth(windows, labels))
    }

    private fun splitIntoWindows(range: FrameRange): List<FrameRange> {
        val count = (range.length + WINDOW_FRAMES / 2) / WINDOW_FRAMES
        if (count <= 1) return listOf(range)
        return List(count) { index ->
            FrameRange(range.start + range.length * index / count, range.start + range.length * (index + 1) / count)
        }
    }

    // --- Pencere gömmeleri ---

    private fun embeddings(features: FrameFeatures, windows: List<FrameRange>): Array<FloatArray> {
        val raw = Array(windows.size) { embedding(features, windows[it]) }
        val dimensions = raw[0].size
        for (dimension in 0 until dimensions) {
            val mean = raw.sumOf { it[dimension].toDouble() } / raw.size
            val deviation = sqrt(raw.sumOf { (it[dimension] - mean) * (it[dimension] - mean) } / raw.size)
            val weight = if (dimension == dimensions - 1) PITCH_WEIGHT else 1.0
            raw.forEach { it[dimension] = ((it[dimension] - mean) / (deviation + 1e-6) * weight).toFloat() }
        }
        return raw
    }

    private fun embedding(features: FrameFeatures, window: FrameRange): FloatArray {
        val count = FeatureExtractor.MFCC_COUNT
        val result = FloatArray(count + 1)
        // Yalnızca pencerenin gür kareleri kullanılır; konuşma arası gürültü sesi kimlikten uzaklaştırır.
        val threshold = features.energyDb.copyOfRange(window.start, window.end).sortedArray()[window.length * 4 / 10]
        val frames = (window.start until window.end).filter { features.energyDb[it] >= threshold }
        for (coefficient in 0 until count) {
            result[coefficient] = (frames.sumOf { features.mfccAt(it, coefficient).toDouble() } / frames.size).toFloat()
        }
        val pitches = frames.map { features.pitchHz[it] }.filter { it > 0f }.sorted()
        result[count] = ln(if (pitches.isEmpty()) DEFAULT_PITCH else pitches[pitches.size / 2])
        return result
    }

    // --- Ortalama bağlantılı hiyerarşik kümeleme ---

    private fun cluster(points: Array<FloatArray>, requestedCount: Int?): IntArray {
        // Çok uzun kayıtlarda uzaklık matrisi büyümesin diye kümeleme örneklenir, kalanlar en yakına atanır.
        val stride = (points.size + MAX_CLUSTER_POINTS - 1) / MAX_CLUSTER_POINTS
        val sample = points.indices.step(stride).map { points[it] }
        val distances = Array(sample.size) { i -> FloatArray(sample.size) { j -> distance(sample[i], sample[j]) } }
        val partitions = agglomerate(distances)
        val labels = if (requestedCount != null) partitions[minOf(requestedCount, sample.size)]!! else choosePartition(distances, partitions)
        val centroids = centroids(sample, labels)
        return IntArray(points.size) { index -> centroids.indices.minBy { distance(points[index], centroids[it]) } }
    }

    /** Birleştirme sırasında 1..[MAX_SPEAKERS] kümeli tüm bölünmeleri saklar. */
    private fun agglomerate(source: Array<FloatArray>): Map<Int, IntArray> {
        val size = source.size
        val distances = Array(size) { source[it].copyOf() }
        val weights = IntArray(size) { 1 }
        val owner = IntArray(size) { it }
        val active = (0 until size).toMutableList()
        val nearest = IntArray(size) { nearestOf(it, active, distances) }
        val partitions = mutableMapOf<Int, IntArray>()
        while (true) {
            if (active.size <= MAX_SPEAKERS) partitions[active.size] = relabel(owner)
            if (active.size == 1) return partitions
            val first = active.minBy { distances[it][nearest[it]] }
            val second = nearest[first]
            for (other in active) {
                if (other == first || other == second) continue
                val merged = (distances[first][other] * weights[first] + distances[second][other] * weights[second]) /
                    (weights[first] + weights[second])
                distances[first][other] = merged
                distances[other][first] = merged
            }
            weights[first] += weights[second]
            active.remove(second)
            for (index in owner.indices) if (owner[index] == second) owner[index] = first
            if (active.size == 1) continue
            for (index in active) {
                if (index == first || nearest[index] == first || nearest[index] == second) {
                    nearest[index] = nearestOf(index, active, distances)
                }
            }
        }
    }

    private fun nearestOf(index: Int, active: List<Int>, distances: Array<FloatArray>): Int {
        var best = -1
        for (other in active) {
            if (other != index && (best < 0 || distances[index][other] < distances[index][best])) best = other
        }
        return best
    }

    private fun choosePartition(distances: Array<FloatArray>, partitions: Map<Int, IntArray>): IntArray {
        val best = partitions.filterKeys { it >= 2 }
            .filterValues { labels -> labels.toList().groupingBy { it }.eachCount().values.min() >= MIN_WINDOWS_PER_SPEAKER }
            .mapValues { (_, labels) -> silhouette(distances, labels) }
            .maxByOrNull { it.value }
        // Kümeler belirgin ayrışmıyorsa kaydı bölmemek, tek konuşmacıyı ikiye ayırmaktan iyidir.
        return if (best == null || best.value < MIN_SILHOUETTE) partitions.getValue(1) else partitions.getValue(best.key)
    }

    private fun silhouette(distances: Array<FloatArray>, labels: IntArray): Double {
        val clusterCount = labels.max() + 1
        val sizes = IntArray(clusterCount).also { sizes -> labels.forEach { sizes[it]++ } }
        return labels.indices.sumOf { index ->
            val sums = DoubleArray(clusterCount)
            for (other in labels.indices) sums[labels[other]] += distances[index][other].toDouble()
            val own = if (sizes[labels[index]] > 1) sums[labels[index]] / (sizes[labels[index]] - 1) else 0.0
            val nearestOther = (0 until clusterCount).filter { it != labels[index] }.minOf { sums[it] / sizes[it] }
            (nearestOther - own) / maxOf(own, nearestOther, 1e-6)
        } / labels.size
    }

    private fun centroids(points: List<FloatArray>, labels: IntArray): List<FloatArray> =
        List(labels.max() + 1) { label ->
            val members = points.filterIndexed { index, _ -> labels[index] == label }
            FloatArray(points[0].size) { dimension -> members.map { it[dimension] }.average().toFloat() }
        }

    private fun distance(first: FloatArray, second: FloatArray): Float {
        var sum = 0f
        for (index in first.indices) sum += (first[index] - second[index]) * (first[index] - second[index])
        return sqrt(sum)
    }

    // --- Son işlem ---

    /** İki yanı aynı konuşmacı olan tek kısa pencere büyük olasılıkla hatalı etikettir. */
    private fun smooth(windows: List<FrameRange>, labels: IntArray): IntArray {
        val result = labels.copyOf()
        for (index in 1 until labels.size - 1) {
            val isIsland = labels[index - 1] == labels[index + 1] && labels[index] != labels[index - 1]
            val isContiguous = windows[index].start == windows[index - 1].end && windows[index].end == windows[index + 1].start
            if (isIsland && isContiguous) result[index] = labels[index - 1]
        }
        return result
    }

    private fun mergeWindows(windows: List<FrameRange>, labels: IntArray): List<SpeakerSegment> {
        val ordered = relabel(labels)
        val segments = mutableListOf<SpeakerSegment>()
        windows.forEachIndexed { index, window ->
            val startMs = window.start.toLong() * FeatureExtractor.FRAME_MS
            val endMs = window.end.toLong() * FeatureExtractor.FRAME_MS
            val last = segments.lastOrNull()
            if (last != null && last.speaker == ordered[index] && startMs - last.endMs <= MAX_MERGE_GAP_MS) {
                segments[segments.lastIndex] = last.copy(endMs = endMs)
            } else {
                segments += SpeakerSegment(startMs, endMs, ordered[index])
            }
        }
        return segments
    }

    /** Küme numaralarını ilk görülme sırasına göre 0, 1, 2... yapar. */
    private fun relabel(labels: IntArray): IntArray {
        val order = LinkedHashMap<Int, Int>()
        return IntArray(labels.size) { order.getOrPut(labels[it]) { order.size } }
    }

    companion object {
        const val MAX_SPEAKERS = 6
        private const val WINDOW_FRAMES = 150
        private const val MAX_CLUSTER_POINTS = 1_200
        private const val MIN_WINDOWS_PER_SPEAKER = 2
        private const val MIN_SILHOUETTE = 0.22
        private const val MAX_MERGE_GAP_MS = 1_200
        private const val PITCH_WEIGHT = 2.5
        private const val DEFAULT_PITCH = 150f
    }
}
