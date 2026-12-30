package com.kadirinux.notdefteri.export

import android.content.Context
import android.graphics.Bitmap
import android.graphics.Color
import android.graphics.Paint
import android.graphics.RectF
import android.graphics.Typeface
import android.graphics.pdf.PdfDocument
import android.text.Layout
import android.text.SpannableStringBuilder
import android.text.Spanned
import android.text.StaticLayout
import android.text.TextPaint
import android.text.style.RelativeSizeSpan
import android.text.style.StyleSpan
import androidx.core.content.res.ResourcesCompat
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.export.ExportedNote
import com.kadirinux.notdefteri.core.text.RichStyle
import com.kadirinux.notdefteri.data.files.ImageLoader
import com.kadirinux.notdefteri.domain.model.Attachment
import dagger.hilt.android.qualifiers.ApplicationContext
import java.io.OutputStream
import javax.inject.Inject

/** Notu A4 sayfalara dizer; Android'in kendi PDF yazıcısını kullanır. */
class PdfWriter @Inject constructor(
    @param:ApplicationContext private val context: Context,
    private val images: ImageLoader,
) {
    suspend fun write(note: ExportedNote, imageAttachments: List<Attachment>, output: OutputStream) {
        val document = PdfDocument()
        try {
            val pages = Pages(document)
            pages.start()
            pages.drawText(formatText(note))
            for (attachment in imageAttachments) images.load(attachment.storedName, MAX_IMAGE_PX)?.let(pages::drawImage)
            pages.finish()
            document.writeTo(output)
        } finally {
            document.close()
        }
    }

    private fun formatText(note: ExportedNote): CharSequence = SpannableStringBuilder().apply {
        if (note.title.isNotBlank()) {
            append(note.title)
            setSpan(StyleSpan(Typeface.BOLD), 0, length, Spanned.SPAN_EXCLUSIVE_EXCLUSIVE)
            setSpan(RelativeSizeSpan(1.7f), 0, length, Spanned.SPAN_EXCLUSIVE_EXCLUSIVE)
            append("\n\n")
        }
        if (note.tags.isNotEmpty()) append(note.tags.joinToString("  ") { "#$it" }).append("\n\n")
        val bodyStart = length
        append(note.body.text)
        for (span in note.body.spans) {
            val range = bodyStart + span.start to bodyStart + span.end
            when (span.style) {
                RichStyle.BOLD -> setSpan(StyleSpan(Typeface.BOLD), range.first, range.second, 0)
                RichStyle.ITALIC -> setSpan(StyleSpan(Typeface.ITALIC), range.first, range.second, 0)
                RichStyle.HEADING -> {
                    setSpan(StyleSpan(Typeface.BOLD), range.first, range.second, 0)
                    setSpan(RelativeSizeSpan(1.35f), range.first, range.second, 0)
                }
            }
        }
        note.transcripts.forEach { append("\n\n").append(it) }
    }

    private inner class Pages(private val document: PdfDocument) {
        private val paint = TextPaint(Paint.ANTI_ALIAS_FLAG).apply {
            textSize = 12f
            color = Color.rgb(0x3C, 0x3C, 0x3C)
            typeface = ResourcesCompat.getFont(context, R.font.nunito_regular)
        }
        private var page: PdfDocument.Page? = null
        private var cursorY = MARGIN
        private var pageCount = 0

        private fun currentPage(): PdfDocument.Page = page ?: newPage()

        private fun newPage(): PdfDocument.Page {
            finish()
            cursorY = MARGIN
            return document.startPage(PdfDocument.PageInfo.Builder(PAGE_WIDTH, PAGE_HEIGHT, ++pageCount).create()).also { page = it }
        }

        /** Boş notta da geçerli (en az bir sayfalı) PDF oluşsun. */
        fun start() {
            newPage()
        }

        fun drawText(text: CharSequence) {
            val layout = StaticLayout.Builder.obtain(text, 0, text.length, paint, PAGE_WIDTH - 2 * MARGIN)
                .setAlignment(Layout.Alignment.ALIGN_NORMAL).setLineSpacing(0f, 1.2f).build()
            var line = 0
            while (line < layout.lineCount) {
                currentPage()
                val top = layout.getLineTop(line)
                var last = line
                while (last + 1 < layout.lineCount && cursorY + layout.getLineBottom(last + 1) - top <= PAGE_HEIGHT - MARGIN) last++
                val bottom = layout.getLineBottom(last)
                currentPage().canvas.apply {
                    save()
                    translate(MARGIN.toFloat(), (cursorY - top).toFloat())
                    clipRect(0, top, layout.width, bottom)
                    layout.draw(this)
                    restore()
                }
                cursorY += bottom - top
                line = last + 1
                if (line < layout.lineCount) newPage()
            }
        }

        fun drawImage(bitmap: Bitmap) {
            val width = PAGE_WIDTH - 2f * MARGIN
            val scale = minOf(width / bitmap.width, (PAGE_HEIGHT - 2f * MARGIN) / bitmap.height, 1f)
            val height = bitmap.height * scale
            currentPage()
            if (cursorY + IMAGE_GAP + height > PAGE_HEIGHT - MARGIN) newPage()
            val top = cursorY + IMAGE_GAP.toFloat().coerceAtMost(PAGE_HEIGHT - MARGIN - cursorY - height).coerceAtLeast(0f)
            currentPage().canvas.drawBitmap(bitmap, null, RectF(MARGIN.toFloat(), top, MARGIN + bitmap.width * scale, top + height), null)
            cursorY = (top + height).toInt()
        }

        fun finish() {
            page?.let(document::finishPage)
            page = null
        }
    }

    private companion object {
        const val PAGE_WIDTH = 595
        const val PAGE_HEIGHT = 842
        const val MARGIN = 48
        const val IMAGE_GAP = 16
        const val MAX_IMAGE_PX = 1_600
    }
}
