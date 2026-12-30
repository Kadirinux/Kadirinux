package com.kadirinux.notdefteri.core.security

import java.io.Closeable
import java.io.EOFException
import java.io.File
import java.io.FilterOutputStream
import java.io.IOException
import java.io.InputStream
import java.io.OutputStream
import java.io.RandomAccessFile
import java.nio.ByteBuffer
import java.security.SecureRandom
import javax.crypto.Cipher
import javax.crypto.SecretKey
import javax.crypto.spec.GCMParameterSpec

/**
 * Büyük dosyaları 64 KB'lık parçalar halinde AES-256-GCM ile şifreler. Parçalı yapı sayesinde bir saatlik
 * ses kaydı belleğe alınmadan yazılır ve oynatıcı istediği konuma atlayabilir.
 *
 * Biçim: "NDE1" | 16 bayt dosya kimliği | (12 bayt IV + şifreli parça + 16 bayt etiket)*
 * Dosya kimliği ve parça sırası doğrulanan ek veridir; parçalar yer değiştiremez, başka dosyaya taşınamaz.
 */
object ChunkedCipher {
    internal val MAGIC = "NDE1".toByteArray()
    internal const val FILE_ID_SIZE = 16
    internal const val HEADER_SIZE = 4 + FILE_ID_SIZE
    internal const val CHUNK_SIZE = 64 * 1024
    internal const val IV_SIZE = 12
    internal const val TAG_SIZE = 16
    internal const val RECORD_SIZE = IV_SIZE + CHUNK_SIZE + TAG_SIZE

    fun encryptingStream(output: OutputStream, key: SecretKey): OutputStream = EncryptingStream(output, key)

    fun decryptingStream(input: InputStream, key: SecretKey): InputStream = DecryptingStream(input, key)

    internal fun crypt(mode: Int, key: SecretKey, iv: ByteArray, fileId: ByteArray, index: Long, data: ByteArray, length: Int): ByteArray =
        Cipher.getInstance("AES/GCM/NoPadding").run {
            init(mode, key, GCMParameterSpec(TAG_SIZE * 8, iv))
            updateAAD(ByteBuffer.allocate(FILE_ID_SIZE + 8).put(fileId).putLong(index).array())
            doFinal(data, 0, length)
        }

    private class EncryptingStream(output: OutputStream, private val key: SecretKey) : FilterOutputStream(output) {
        private val random = SecureRandom()
        private val fileId = ByteArray(FILE_ID_SIZE).also(random::nextBytes)
        private val buffer = ByteArray(CHUNK_SIZE)
        private var filled = 0
        private var index = 0L
        private var isClosed = false

        init {
            out.write(MAGIC)
            out.write(fileId)
        }

        override fun write(b: Int) = write(byteArrayOf(b.toByte()), 0, 1)

        override fun write(b: ByteArray, off: Int, len: Int) {
            var offset = off
            var remaining = len
            while (remaining > 0) {
                val count = minOf(remaining, CHUNK_SIZE - filled)
                b.copyInto(buffer, filled, offset, offset + count)
                filled += count
                offset += count
                remaining -= count
                if (filled == CHUNK_SIZE) writeChunk()
            }
        }

        private fun writeChunk() {
            val iv = ByteArray(IV_SIZE).also(random::nextBytes)
            out.write(iv)
            out.write(crypt(Cipher.ENCRYPT_MODE, key, iv, fileId, index++, buffer, filled))
            filled = 0
        }

        override fun close() {
            if (isClosed) return
            isClosed = true
            out.use { if (filled > 0) writeChunk() }
        }
    }

    private class DecryptingStream(private val input: InputStream, private val key: SecretKey) : InputStream() {
        private val fileId: ByteArray
        private var chunk = ByteArray(0)
        private var position = 0
        private var index = 0L

        init {
            val header = input.readNBytesCompat(HEADER_SIZE)
            fileId = parseHeader(header)
        }

        override fun read(): Int = if (fill()) chunk[position++].toInt() and 0xFF else -1

        override fun read(b: ByteArray, off: Int, len: Int): Int {
            if (len == 0) return 0
            if (!fill()) return -1
            val count = minOf(len, chunk.size - position)
            chunk.copyInto(b, off, position, position + count)
            position += count
            return count
        }

        private fun fill(): Boolean {
            if (position < chunk.size) return true
            val record = input.readNBytesCompat(RECORD_SIZE)
            if (record.isEmpty()) return false
            chunk = decryptRecord(record, key, fileId, index++)
            position = 0
            return chunk.isNotEmpty()
        }

        override fun close() = input.close()
    }

    internal fun parseHeader(header: ByteArray): ByteArray {
        if (header.size != HEADER_SIZE || !header.copyOf(MAGIC.size).contentEquals(MAGIC)) {
            throw IOException("Dosya beklenen şifreli biçimde değil")
        }
        return header.copyOfRange(MAGIC.size, HEADER_SIZE)
    }

    internal fun decryptRecord(record: ByteArray, key: SecretKey, fileId: ByteArray, index: Long): ByteArray {
        if (record.size <= IV_SIZE + TAG_SIZE) throw EOFException("Eksik şifreli parça")
        val iv = record.copyOf(IV_SIZE)
        val body = record.copyOfRange(IV_SIZE, record.size)
        return crypt(Cipher.DECRYPT_MODE, key, iv, fileId, index, body, body.size)
    }

    // InputStream.readNBytes Android'de API 33 gerektirir.
    private fun InputStream.readNBytesCompat(count: Int): ByteArray {
        val result = ByteArray(count)
        var filled = 0
        while (filled < count) {
            val read = read(result, filled, count - filled)
            if (read < 0) break
            filled += read
        }
        return result.copyOf(filled)
    }
}

/** Şifreli dosyada rastgele konumdan okuma (ses oynatıcı için). */
class EncryptedFileReader(file: File, private val key: SecretKey) : Closeable {
    private val source = RandomAccessFile(file, "r")
    private val fileId: ByteArray
    private var cachedIndex = -1L
    private var cachedChunk = ByteArray(0)

    val length: Long

    init {
        val header = ByteArray(minOf(source.length(), ChunkedCipher.HEADER_SIZE.toLong()).toInt())
        source.readFully(header)
        fileId = ChunkedCipher.parseHeader(header)
        val body = source.length() - ChunkedCipher.HEADER_SIZE
        val fullChunks = body / ChunkedCipher.RECORD_SIZE
        val overhead = ChunkedCipher.IV_SIZE + ChunkedCipher.TAG_SIZE
        val tail = (body % ChunkedCipher.RECORD_SIZE - overhead).coerceAtLeast(0)
        length = fullChunks * ChunkedCipher.CHUNK_SIZE + tail
    }

    /** Okunan bayt sayısını, dosya sonunda -1 döndürür. */
    @Synchronized
    fun readAt(position: Long, buffer: ByteArray, offset: Int, size: Int): Int {
        if (position >= length) return -1
        var copied = 0
        while (copied < size && position + copied < length) {
            val absolute = position + copied
            val chunk = chunkAt(absolute / ChunkedCipher.CHUNK_SIZE)
            val chunkOffset = (absolute % ChunkedCipher.CHUNK_SIZE).toInt()
            val count = minOf(size - copied, chunk.size - chunkOffset)
            chunk.copyInto(buffer, offset + copied, chunkOffset, chunkOffset + count)
            copied += count
        }
        return copied
    }

    private fun chunkAt(index: Long): ByteArray {
        if (index != cachedIndex) {
            val start = ChunkedCipher.HEADER_SIZE + index * ChunkedCipher.RECORD_SIZE
            val record = ByteArray(minOf(ChunkedCipher.RECORD_SIZE.toLong(), source.length() - start).toInt())
            source.seek(start)
            source.readFully(record)
            cachedChunk = ChunkedCipher.decryptRecord(record, key, fileId, index)
            cachedIndex = index
        }
        return cachedChunk
    }

    override fun close() = source.close()
}
