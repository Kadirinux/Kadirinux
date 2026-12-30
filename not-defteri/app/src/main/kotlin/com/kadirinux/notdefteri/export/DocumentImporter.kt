package com.kadirinux.notdefteri.export

import android.content.Context
import android.net.Uri
import android.provider.OpenableColumns
import android.util.Log
import android.webkit.MimeTypeMap
import com.kadirinux.notdefteri.core.text.MarkdownCodec
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import com.tom_roush.pdfbox.android.PDFBoxResourceLoader
import com.tom_roush.pdfbox.io.MemoryUsageSetting
import com.tom_roush.pdfbox.pdmodel.PDDocument
import com.tom_roush.pdfbox.text.PDFTextStripper
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.IOException
import javax.inject.Inject

/** Dosyaları nota ek olarak alır; metin içeren belgelerin içeriğini de çıkarır. */
class DocumentImporter @Inject constructor(
    @param:ApplicationContext private val context: Context,
    private val files: AttachmentStore,
    private val attachments: AttachmentRepository,
) {
    data class ImportedText(val title: String, val body: RichText)

    /** Dosyayı şifreleyip nota ekler. */
    suspend fun attach(noteId: Long, uri: Uri) = withContext(Dispatchers.IO) {
        val info = describe(uri)
        if (info.sizeBytes > MAX_ATTACHMENT_BYTES) throw IOException("Dosya çok büyük: ${info.sizeBytes}")
        val storedName = open(uri).use(files::save)
        // Çözülebilen görseller önizlemeli gösterilir; SVG gibi diğerleri dosya olarak kalır.
        val isImage = info.mimeType.startsWith("image/") && !info.mimeType.contains("svg")
        attachments.add(noteId, if (isImage) AttachmentKind.IMAGE else AttachmentKind.FILE, storedName, info.name, info.mimeType)
    }

    /** Belgenin metnini çıkarır; metin yoksa ya da tür desteklenmiyorsa null döner. */
    suspend fun extractText(uri: Uri): ImportedText? = withContext(Dispatchers.IO) {
        val info = describe(uri)
        val title = info.name.substringBeforeLast('.')
        val isMarkdown = info.name.endsWith(".md", ignoreCase = true) || info.mimeType == "text/markdown"
        val body = when {
            info.mimeType == "application/pdf" -> extractPdfText(uri)?.let(::RichText)
            isMarkdown -> MarkdownCodec.decode(readText(uri))
            info.mimeType.startsWith("text/") -> RichText(readText(uri))
            else -> null
        }
        body?.takeUnless { it.isBlank }?.let { ImportedText(title, it) }
    }

    private fun extractPdfText(uri: Uri): String? = try {
        PDFBoxResourceLoader.init(context)
        // Büyük PDF'ler bellek yerine geçici dosyada işlenir.
        val memory = MemoryUsageSetting.setupMixed(PDF_MEMORY_BYTES).setTempDir(context.cacheDir)
        open(uri).use { input -> PDDocument.load(input, memory).use { PDFTextStripper().getText(it) } }
            .replace("\r\n", "\n").trim().take(MAX_TEXT_LENGTH)
    } catch (error: IOException) {
        // Parolalı ya da bozuk PDF: metin çıkmaz ama dosya ek olarak yine saklanır.
        Log.w(TAG, "PDF metni okunamadı", error)
        null
    }

    private fun readText(uri: Uri): String = open(uri).bufferedReader().use { reader ->
        val buffer = CharArray(MAX_TEXT_LENGTH)
        var length = 0
        while (length < buffer.size) {
            val count = reader.read(buffer, length, buffer.size - length)
            if (count < 0) break
            length += count
        }
        String(buffer, 0, length).replace("\r\n", "\n")
    }

    private fun open(uri: Uri) = context.contentResolver.openInputStream(uri) ?: throw IOException("Dosya açılamadı")

    private data class FileInfo(val name: String, val mimeType: String, val sizeBytes: Long)

    private fun describe(uri: Uri): FileInfo {
        var name: String? = null
        var size = 0L
        context.contentResolver.query(uri, arrayOf(OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE), null, null, null)?.use {
            if (it.moveToFirst()) {
                name = it.getString(0)
                size = if (it.isNull(1)) 0 else it.getLong(1)
            }
        }
        val fileName = name ?: uri.lastPathSegment?.substringAfterLast('/') ?: "ek"
        val guessed = MimeTypeMap.getSingleton().getMimeTypeFromExtension(fileName.substringAfterLast('.', "").lowercase())
        return FileInfo(fileName, context.contentResolver.getType(uri) ?: guessed ?: "application/octet-stream", size)
    }

    private companion object {
        const val TAG = "DocumentImporter"
        const val MAX_TEXT_LENGTH = 200_000
        const val MAX_ATTACHMENT_BYTES = 200L * 1024 * 1024
        const val PDF_MEMORY_BYTES = 32L * 1024 * 1024
    }
}
