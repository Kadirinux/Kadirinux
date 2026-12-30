package com.kadirinux.notdefteri.data.files

import android.graphics.Bitmap
import android.graphics.BitmapFactory
import android.graphics.Matrix
import android.util.LruCache
import androidx.exifinterface.media.ExifInterface
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import javax.inject.Inject
import javax.inject.Singleton

/** Şifreli görselleri küçültülmüş bitmap olarak çözer. */
@Singleton
class ImageLoader @Inject constructor(private val files: AttachmentStore) {
    private val cache = object : LruCache<String, Bitmap>((Runtime.getRuntime().maxMemory() / 8 / 1024).toInt()) {
        override fun sizeOf(key: String, value: Bitmap): Int = value.byteCount / 1024
    }

    suspend fun load(storedName: String, maxSizePx: Int): Bitmap? = withContext(Dispatchers.IO) {
        val key = "$storedName@$maxSizePx"
        cache.get(key) ?: decode(storedName, maxSizePx)?.also { cache.put(key, it) }
    }

    private fun decode(storedName: String, maxSizePx: Int): Bitmap? {
        val bounds = BitmapFactory.Options().apply { inJustDecodeBounds = true }
        files.input(storedName).use { BitmapFactory.decodeStream(it, null, bounds) }
        if (bounds.outWidth <= 0) return null
        var sampleSize = 1
        while (maxOf(bounds.outWidth, bounds.outHeight) / (sampleSize * 2) >= maxSizePx) sampleSize *= 2
        val options = BitmapFactory.Options().apply { inSampleSize = sampleSize }
        val bitmap = files.input(storedName).use { BitmapFactory.decodeStream(it, null, options) } ?: return null
        return rotate(bitmap, files.input(storedName).use { ExifInterface(it).rotationDegrees })
    }

    private fun rotate(bitmap: Bitmap, degrees: Int): Bitmap {
        if (degrees == 0) return bitmap
        val matrix = Matrix().apply { postRotate(degrees.toFloat()) }
        return Bitmap.createBitmap(bitmap, 0, 0, bitmap.width, bitmap.height, matrix, true)
    }
}
