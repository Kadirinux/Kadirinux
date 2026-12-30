package com.kadirinux.notdefteri.export

import android.content.Context
import android.content.Intent
import android.net.Uri
import androidx.core.app.ShareCompat
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.export.ExportedNote
import com.kadirinux.notdefteri.core.export.NoteExporter
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.repository.FolderRepository
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.IOException
import java.io.OutputStream
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import javax.inject.Inject

enum class ExportFormat(val extension: String, val mimeType: String) {
    MARKDOWN("md", "text/markdown"),
    PDF("pdf", "application/pdf"),
    TEXT("txt", "text/plain"),
    JSON("json", "application/json"),
}

/** Tek bir notu, yalnızca kullanıcının seçtiği konuma yazar. */
class NoteFileExporter @Inject constructor(
    @param:ApplicationContext private val context: Context,
    private val folders: FolderRepository,
    private val files: AttachmentStore,
    private val pdfWriter: PdfWriter,
) {
    suspend fun export(note: Note, format: ExportFormat, target: Uri) = withContext(Dispatchers.IO) {
        val output = context.contentResolver.openOutputStream(target, "wt") ?: throw IOException("Dosya açılamadı")
        output.use { write(note, format, it) }
    }

    /** Paylaşım için geçici dosya üretir; kopya, uygulama yeniden açıldığında silinir. */
    suspend fun shareIntent(note: Note, format: ExportFormat): Intent = withContext(Dispatchers.IO) {
        val file = files.newSharedFile(NoteExporter.fileName(note.title, format.extension))
        file.outputStream().use { write(note, format, it) }
        ShareCompat.IntentBuilder(context).setType(format.mimeType).setStream(files.uriFor(file))
            .setSubject(note.title).createChooserIntent()
            .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION or Intent.FLAG_ACTIVITY_NEW_TASK)
    }

    suspend fun shareTextIntent(note: Note): Intent = ShareCompat.IntentBuilder(context).setType("text/plain")
        .setSubject(note.title).setText(NoteExporter.toPlainText(note.toExported()).trim())
        .createChooserIntent().addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)

    private suspend fun write(note: Note, format: ExportFormat, output: OutputStream) {
        val exported = note.toExported()
        when (format) {
            ExportFormat.MARKDOWN -> output.write(NoteExporter.toMarkdown(exported).toByteArray())
            ExportFormat.TEXT -> output.write(NoteExporter.toPlainText(exported).toByteArray())
            ExportFormat.JSON -> output.write(NoteExporter.toJson(exported).toByteArray())
            ExportFormat.PDF -> {
                val images = note.attachments.filter { it.kind == AttachmentKind.IMAGE || it.kind == AttachmentKind.DRAWING }
                pdfWriter.write(exported, images, output)
            }
        }
    }

    private suspend fun Note.toExported() = ExportedNote(
        title = title,
        body = body,
        folder = folderId?.let { id -> folders.getAll().firstOrNull { it.id == id }?.name },
        tags = tags.map { it.name },
        createdAt = formatIso(createdAt),
        updatedAt = formatIso(updatedAt),
        transcripts = attachments.mapNotNull { it.transcript }.map(::formatTranscript).filter(String::isNotBlank),
    )

    private fun formatTranscript(transcript: Transcript): String = transcript.visibleSegments().joinToString("\n") { segment ->
        val name = transcript.speakerNames[segment.speaker] ?: context.getString(R.string.speaker_name, segment.speaker + 1)
        "$name: ${segment.text}"
    }

    private fun formatIso(millis: Long): String =
        DateTimeFormatter.ISO_OFFSET_DATE_TIME.format(Instant.ofEpochMilli(millis).atZone(ZoneId.systemDefault()))
}
