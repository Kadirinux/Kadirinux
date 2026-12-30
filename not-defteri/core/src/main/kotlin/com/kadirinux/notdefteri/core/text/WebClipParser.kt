package com.kadirinux.notdefteri.core.text

data class WebClip(val url: String, val title: String, val summary: String)

/**
 * Tarayıcının paylaştığı metinden bağlantı, başlık ve özeti ayırır.
 * Uygulamanın internet izni olmadığı için sayfa indirilmez; yalnızca paylaşılan içerik kullanılır.
 */
object WebClipParser {
    private val URL = Regex("https?://[^\\s<>\"]+", RegexOption.IGNORE_CASE)

    fun parse(subject: String?, sharedText: String): WebClip? {
        val match = URL.find(sharedText) ?: return null
        val url = match.value.trimEnd('.', ',', ')', ';')
        val remainder = sharedText.replace(match.value, " ").trim().trim('"', '“', '”').trim()
        val host = url.substringAfter("://").substringBefore('/').removePrefix("www.")
        val firstLine = remainder.lineSequence().firstOrNull()?.trim().orEmpty()
        val title = subject?.trim()?.takeIf(String::isNotEmpty)
            ?: firstLine.takeIf { it.isNotEmpty() && it.length <= MAX_TITLE_LENGTH }
            ?: host
        val summary = if (remainder == title) "" else remainder.removePrefix("$title\n").trim()
        return WebClip(url, title, summary)
    }

    private const val MAX_TITLE_LENGTH = 120
}
