package com.kadirinux.notdefteri.core.text

data class EditResult(val value: RichText, val selectionStart: Int, val selectionEnd: Int)

/** Zengin metin düzenleme işlemleri. Durumsuzdur, bu yüzden Android olmadan test edilir. */
object RichTextEditing {

    /**
     * Klavyeden gelen yeni metni mevcut biçimlerle birleştirir.
     * @param typingStyles yeni yazılan karakterlere uygulanacak biçimler; null ise soldaki karakterden devralınır.
     */
    fun applyInput(
        old: RichText,
        newText: String,
        selectionStart: Int,
        selectionEnd: Int = selectionStart,
        typingStyles: Set<RichStyle>? = null,
    ): EditResult {
        if (old.text == newText) return EditResult(old, selectionStart, selectionEnd)
        val change = diff(old.text, newText, selectionStart)
        val spliced = splice(old, change, typingStyles)
        return when {
            change.inserted == "\n" -> continueList(spliced, change.start, selectionStart)
            change.inserted.isEmpty() && change.removedLength == 1 ->
                removeBrokenPrefix(old, spliced, change.start, selectionStart)
            else -> EditResult(spliced, selectionStart, selectionEnd)
        }
    }

    fun toggleInline(value: RichText, style: RichStyle, start: Int, end: Int): RichText {
        if (start == end) return value
        val masks = value.toMasks()
        val enable = (start until end).any { value.text[it] != '\n' && masks[it] and style.bit == 0 }
        for (index in start until end) {
            if (value.text[index] == '\n') continue
            masks[index] = if (enable) masks[index] or style.bit else masks[index] and style.bit.inv()
        }
        return RichText(value.text, masks.toSpans())
    }

    fun toggleHeading(value: RichText, start: Int, end: Int): RichText {
        val range = lineRange(value.text, start, end)
        val masks = value.toMasks()
        val enable = range.any { value.text[it] != '\n' && masks[it] and RichStyle.HEADING.bit == 0 }
        for (index in range) {
            if (value.text[index] == '\n') continue
            val bit = RichStyle.HEADING.bit
            masks[index] = if (enable) masks[index] or bit else masks[index] and bit.inv()
        }
        return RichText(value.text, masks.toSpans())
    }

    /** Seçili satırlara madde/onay kutusu ekler; hepsi zaten o türdeyse kaldırır. */
    fun toggleLinePrefix(value: RichText, prefix: String, start: Int, end: Int): EditResult {
        val range = lineRange(value.text, start, end)
        val block = value.text.substring(range.first, range.last + 1)
        val lines = block.split("\n")
        val removeAll = lines.all { isSameKind(linePrefix(it), prefix) }
        var current = value
        var offset = range.first
        var newStart = start
        var newEnd = end
        for (line in lines) {
            val oldPrefix = linePrefix(line).orEmpty()
            val newPrefix = if (removeAll) "" else prefix
            current = splice(current, Change(offset, oldPrefix.length, newPrefix), emptySet())
            val delta = newPrefix.length - oldPrefix.length
            if (newStart >= offset) newStart = (newStart + delta).coerceAtLeast(offset)
            if (newEnd >= offset) newEnd = (newEnd + delta).coerceAtLeast(offset)
            offset += line.length + delta + 1
        }
        return EditResult(current, newStart, newEnd)
    }

    /** [offset] konumunun bulunduğu satırdaki onay kutusunu değiştirir; satırda kutu yoksa null döner. */
    fun toggleCheckboxAt(value: RichText, offset: Int): RichText? {
        val lineStart = lineStart(value.text, offset.coerceIn(0, value.text.length))
        val replacement = when {
            value.text.startsWith(RichText.UNCHECKED, lineStart) -> RichText.CHECKED
            value.text.startsWith(RichText.CHECKED, lineStart) -> RichText.UNCHECKED
            else -> return null
        }
        return value.copy(text = value.text.replaceRange(lineStart, lineStart + replacement.length, replacement))
    }

    fun append(value: RichText, addition: RichText): RichText {
        if (value.text.isEmpty()) return addition
        val base = if (value.text.endsWith("\n")) value.text else value.text + "\n"
        val moved = addition.spans.map { it.copy(start = it.start + base.length, end = it.end + base.length) }
        return RichText(base + addition.text, value.spans + moved)
    }

    /** Verilen satırları onay kutulu satırlara dönüştürür (görev önerisi uygulanırken kullanılır). */
    fun convertLinesToChecklist(value: RichText, lines: Set<String>): RichText {
        var current = value
        var offset = 0
        for (line in value.text.split("\n")) {
            val convert = line.trim() in lines && linePrefix(line) !in setOf(RichText.UNCHECKED, RichText.CHECKED)
            val oldPrefix = linePrefix(line).orEmpty()
            val delta = if (convert) RichText.UNCHECKED.length - oldPrefix.length else 0
            if (convert) current = splice(current, Change(offset, oldPrefix.length, RichText.UNCHECKED), emptySet())
            offset += line.length + delta + 1
        }
        return current
    }

    fun linePrefix(line: String): String? = RichText.LINE_PREFIXES.firstOrNull(line::startsWith)

    private data class Change(val start: Int, val removedLength: Int, val inserted: String)

    private fun diff(old: String, new: String, cursor: Int): Change {
        // İmleçten sonrasını ortak son ek saymak, "aa" -> "aaa" gibi belirsiz değişiklikleri doğru yere bağlar.
        val maxSuffix = minOf(old.length, new.length - cursor.coerceIn(0, new.length))
        var suffix = 0
        while (suffix < maxSuffix && old[old.length - 1 - suffix] == new[new.length - 1 - suffix]) suffix++
        val maxPrefix = minOf(old.length, new.length) - suffix
        var prefix = 0
        while (prefix < maxPrefix && old[prefix] == new[prefix]) prefix++
        return Change(prefix, old.length - suffix - prefix, new.substring(prefix, new.length - suffix))
    }

    private fun splice(value: RichText, change: Change, typingStyles: Set<RichStyle>?): RichText {
        val text = value.text.replaceRange(change.start, change.start + change.removedLength, change.inserted)
        val old = value.toMasks()
        val inherited = if (change.start > 0) old[change.start - 1] else 0
        val typed = typingStyles?.fold(inherited and RichStyle.HEADING.bit) { mask, style -> mask or style.bit }
            ?: inherited
        val masks = IntArray(text.length)
        old.copyInto(masks, 0, 0, change.start)
        for (index in change.inserted.indices) {
            masks[change.start + index] = if (change.inserted[index] == '\n') 0 else typed
        }
        old.copyInto(masks, change.start + change.inserted.length, change.start + change.removedLength)
        extendHeadings(text, masks)
        return RichText(text, masks.toSpans())
    }

    /** Başlık satır düzeyinde bir biçimdir: satırın bir bölümü başlıksa tamamı başlıktır. */
    private fun extendHeadings(text: String, masks: IntArray) {
        var start = 0
        while (start <= text.length) {
            val end = text.indexOf('\n', start).let { if (it < 0) text.length else it }
            if ((start until end).any { masks[it] and RichStyle.HEADING.bit != 0 }) {
                for (index in start until end) masks[index] = masks[index] or RichStyle.HEADING.bit
            }
            start = end + 1
        }
    }

    private fun continueList(value: RichText, newlineAt: Int, cursor: Int): EditResult {
        val lineStart = lineStart(value.text, newlineAt)
        val line = value.text.substring(lineStart, newlineAt)
        val prefix = linePrefix(line) ?: return EditResult(value, cursor, cursor)
        if (line.length == prefix.length) {
            // Boş maddede Enter: listeyi bitir.
            val ended = splice(value, Change(lineStart, prefix.length + 1, ""), null)
            return EditResult(ended, lineStart, lineStart)
        }
        val next = if (prefix == RichText.CHECKED) RichText.UNCHECKED else prefix
        val continued = splice(value, Change(newlineAt + 1, 0, next), emptySet())
        return EditResult(continued, cursor + next.length, cursor + next.length)
    }

    private fun removeBrokenPrefix(old: RichText, value: RichText, deletedAt: Int, cursor: Int): EditResult {
        val lineStart = lineStart(old.text, deletedAt)
        val prefix = RichText.LINE_PREFIXES.firstOrNull { old.text.startsWith(it, lineStart) }
        val deletedPrefixSpace = prefix != null && deletedAt == lineStart + prefix.length - 1
        if (!deletedPrefixSpace) return EditResult(value, cursor, cursor)
        val cleaned = splice(value, Change(lineStart, prefix!!.length - 1, ""), null)
        return EditResult(cleaned, lineStart, lineStart)
    }

    private fun isSameKind(existing: String?, wanted: String): Boolean =
        existing == wanted || (existing == RichText.CHECKED && wanted == RichText.UNCHECKED)

    private fun lineStart(text: String, offset: Int): Int =
        if (offset == 0) 0 else text.lastIndexOf('\n', offset - 1) + 1

    private fun lineRange(text: String, start: Int, end: Int): IntRange {
        val first = lineStart(text, start)
        val last = text.indexOf('\n', maxOf(first, if (end > start) end - 1 else end))
        return first until (if (last < 0) text.length else last)
    }

    private val RichStyle.bit: Int get() = 1 shl ordinal

    private fun RichText.toMasks(): IntArray = IntArray(text.length).also { masks ->
        spans.forEach { span ->
            for (index in span.start.coerceAtLeast(0) until span.end.coerceAtMost(text.length)) {
                masks[index] = masks[index] or span.style.bit
            }
        }
    }

    private fun IntArray.toSpans(): List<RichSpan> = RichStyle.entries.flatMap { style ->
        val masks = this
        buildList {
            var start = -1
            for (index in 0..masks.size) {
                val active = index < masks.size && masks[index] and style.bit != 0
                if (active && start < 0) start = index
                if (!active && start >= 0) {
                    add(RichSpan(start, index, style))
                    start = -1
                }
            }
        }
    }
}
