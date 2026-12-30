package com.kadirinux.notdefteri.core.text

/** RichText ile Markdown arasında dönüşüm. Dışa aktarma ve .md içe aktarma için kullanılır. */
object MarkdownCodec {
    private const val ESCAPABLE = "\\*_#`"

    fun encode(value: RichText): String {
        var offset = 0
        return value.text.split("\n").joinToString("\n") { line ->
            val encoded = encodeLine(value, line, offset)
            offset += line.length + 1
            encoded
        }
    }

    private fun encodeLine(value: RichText, line: String, lineOffset: Int): String {
        val prefix = RichTextEditing.linePrefix(line).orEmpty()
        val out = StringBuilder()
        val isHeading = line.isNotEmpty() && value.isStyledAt(RichStyle.HEADING, lineOffset)
        if (isHeading) out.append("# ")
        out.append(
            when (prefix) {
                RichText.BULLET -> "- "
                RichText.UNCHECKED -> "- [ ] "
                RichText.CHECKED -> "- [x] "
                else -> ""
            },
        )
        var bold = false
        var italic = false
        for (index in prefix.length..line.length) {
            val inside = index < line.length
            val nextBold = inside && value.isStyledAt(RichStyle.BOLD, lineOffset + index)
            val nextItalic = inside && value.isStyledAt(RichStyle.ITALIC, lineOffset + index)
            if (bold != nextBold || italic != nextItalic) {
                // Biçim değişince önce hepsini kapatıp sonra yeniden açmak iç içe geçme hatasını önler.
                if (italic) out.append("_")
                if (bold) out.append("**")
                if (nextBold) out.append("**")
                if (nextItalic) out.append("_")
                bold = nextBold
                italic = nextItalic
            }
            if (inside) {
                if (line[index] in ESCAPABLE) out.append('\\')
                out.append(line[index])
            }
        }
        return out.toString()
    }

    fun decode(markdown: String): RichText {
        val text = StringBuilder()
        val spans = mutableListOf<RichSpan>()
        markdown.replace("\r\n", "\n").split("\n").forEachIndexed { index, rawLine ->
            if (index > 0) text.append('\n')
            decodeLine(rawLine, text, spans)
        }
        return RichText(text.toString(), spans)
    }

    private val HEADING = Regex("^#{1,6}\\s+")
    private val CHECKBOX = Regex("^\\s*[-*+]\\s+\\[([ xX])\\]\\s+")
    private val BULLET = Regex("^\\s*[-*+]\\s+")

    private fun decodeLine(rawLine: String, text: StringBuilder, spans: MutableList<RichSpan>) {
        var line = rawLine
        val lineStart = text.length
        val isHeading = HEADING.find(line)?.also { line = line.substring(it.range.last + 1) } != null
        val checkbox = CHECKBOX.find(line)
        val bullet = BULLET.find(line)
        if (checkbox != null) {
            text.append(if (checkbox.groupValues[1].isBlank()) RichText.UNCHECKED else RichText.CHECKED)
            line = line.substring(checkbox.range.last + 1)
        } else if (bullet != null) {
            text.append(RichText.BULLET)
            line = line.substring(bullet.range.last + 1)
        }
        decodeInline(line, text, spans)
        if (isHeading && text.length > lineStart) spans += RichSpan(lineStart, text.length, RichStyle.HEADING)
    }

    private fun decodeInline(line: String, text: StringBuilder, spans: MutableList<RichSpan>) {
        var index = 0
        var boldStart = -1
        var italicStart = -1
        while (index < line.length) {
            val char = line[index]
            when {
                char == '\\' && index + 1 < line.length && line[index + 1] in ESCAPABLE -> {
                    text.append(line[index + 1])
                    index += 2
                }
                line.startsWith("**", index) && (boldStart >= 0 || line.indexOf("**", index + 2) > 0) -> {
                    boldStart = toggleSpan(boldStart, text.length, RichStyle.BOLD, spans)
                    index += 2
                }
                (char == '_' || char == '*') && isItalicMarker(line, index, italicStart >= 0) -> {
                    italicStart = toggleSpan(italicStart, text.length, RichStyle.ITALIC, spans)
                    index++
                }
                else -> {
                    text.append(char)
                    index++
                }
            }
        }
    }

    private fun isItalicMarker(line: String, index: Int, isOpen: Boolean): Boolean {
        val before = line.getOrNull(index - 1)
        val after = line.getOrNull(index + 1)
        if (isOpen) return true
        // dosya_adi_2 gibi sözcük içi alt çizgiler biçim değildir.
        val opensWord = (before == null || !before.isLetterOrDigit()) && after != null && !after.isWhitespace()
        return opensWord && line.indexOf(line[index], index + 1) > 0
    }

    private fun toggleSpan(start: Int, position: Int, style: RichStyle, spans: MutableList<RichSpan>): Int {
        if (start < 0) return position
        if (position > start) spans += RichSpan(start, position, style)
        return -1
    }

    private fun RichText.isStyledAt(style: RichStyle, index: Int): Boolean =
        spans.any { it.style == style && index >= it.start && index < it.end }
}
