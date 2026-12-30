package com.kadirinux.notdefteri.data.files

import android.content.Context
import android.net.Uri
import androidx.core.content.FileProvider
import com.kadirinux.notdefteri.core.security.ChunkedCipher
import com.kadirinux.notdefteri.core.security.EncryptedFileReader
import com.kadirinux.notdefteri.data.security.KeyProvider
import com.kadirinux.notdefteri.domain.model.Attachment
import dagger.hilt.android.qualifiers.ApplicationContext
import java.io.File
import java.io.InputStream
import java.io.OutputStream
import java.util.UUID
import javax.inject.Inject
import javax.inject.Singleton

/** Ekleri uygulamanın özel alanında şifreli tutar. */
@Singleton
class AttachmentStore @Inject constructor(
    @param:ApplicationContext private val context: Context,
    private val keys: KeyProvider,
) {
    private val directory: File get() = File(context.filesDir, "attachments").apply { mkdirs() }
    private val sharedCache: File get() = File(context.cacheDir, SHARED_DIRECTORY).apply { mkdirs() }
    private val key get() = keys.key(KeyProvider.Purpose.FILES)

    fun newName(): String = UUID.randomUUID().toString()

    fun output(name: String): OutputStream = ChunkedCipher.encryptingStream(file(name).outputStream().buffered(), key)

    fun input(name: String): InputStream = ChunkedCipher.decryptingStream(file(name).inputStream().buffered(), key)

    fun reader(name: String): EncryptedFileReader = EncryptedFileReader(file(name), key)

    fun save(input: InputStream): String {
        val name = newName()
        try {
            output(name).use { input.copyTo(it) }
        } catch (error: Exception) {
            delete(name)
            throw error
        }
        return name
    }

    fun size(name: String): Long = file(name).length()

    fun delete(name: String) {
        file(name).delete()
    }

    /** Veritabanında kaydı kalmamış dosyaları temizler (ör. yarıda kesilen içe aktarma). */
    fun deleteOrphans(knownNames: Set<String>) {
        val cutoff = System.currentTimeMillis() - ORPHAN_AGE_MS
        directory.listFiles().orEmpty()
            .filter { it.name !in knownNames && it.lastModified() < cutoff }
            .forEach(File::delete)
    }

    /** Başka bir uygulamada açmak ya da paylaşmak için geçici, çözülmüş kopya üretir. */
    fun decryptForSharing(attachment: Attachment): Uri {
        val safeName = attachment.displayName.replace(Regex("[\\\\/:*?\"<>|]"), "_").takeLast(80).ifBlank { "ek" }
        val folder = File(sharedCache, attachment.id.toString()).apply { mkdirs() }
        val target = File(folder, safeName)
        input(attachment.storedName).use { source -> target.outputStream().use { source.copyTo(it) } }
        return uriFor(target)
    }

    fun newCameraFile(): File = File(sharedCache, "camera-${UUID.randomUUID()}.jpg")

    fun newSharedFile(name: String): File = File(sharedCache, name)

    fun uriFor(file: File): Uri = FileProvider.getUriForFile(context, "${context.packageName}.files", file)

    /** Çözülmüş geçici kopyalar kalıcı olmasın diye uygulama her açıldığında silinir. */
    fun clearSharedCache() {
        File(context.cacheDir, SHARED_DIRECTORY).deleteRecursively()
    }

    private fun file(name: String): File {
        require(NAME_PATTERN.matches(name)) { "Geçersiz ek adı" }
        return File(directory, name)
    }

    private companion object {
        const val SHARED_DIRECTORY = "shared"
        const val ORPHAN_AGE_MS = 24 * 60 * 60 * 1000L
        // Yedekten gelen adlar da buradan geçer; yol geçişi ("../") engellenir.
        val NAME_PATTERN = Regex("[0-9a-f-]{36}")
    }
}
