package com.kadirinux.notdefteri.core.text

/**
 * Arama ve kural eşleştirme için metni sadeleştirir: küçük harf, Türkçe karaktersiz, düz kesme işareti.
 * Dönüşüm karakter sayısını KORUR; böylece sadeleştirilmiş metinde bulunan konumlar özgün metinde de geçerlidir.
 */
fun String.folded(): String = buildString(length) {
    for (char in this@folded) append(foldChar(char))
}

private fun foldChar(char: Char): Char = when (char) {
    'İ', 'I', 'ı', 'î', 'Î' -> 'i'
    'Ş', 'ş' -> 's'
    'Ğ', 'ğ' -> 'g'
    'Ü', 'ü', 'û', 'Û' -> 'u'
    'Ö', 'ö' -> 'o'
    'Ç', 'ç' -> 'c'
    'â', 'Â' -> 'a'
    '’', '‘', '`', '´' -> '\''
    '\u00A0', '\t' -> ' '
    else -> char.lowercaseChar()
}

private val WORD_REGEX = Regex("[\\p{L}\\p{N}]+")

/** Metindeki sözcükleri sadeleştirilmiş biçimde döndürür. */
fun String.foldedWords(): List<String> = WORD_REGEX.findAll(folded()).map { it.value }.toList()

/** "16.30" ve "15.01.2027" gibi noktalı ifadeleri bölmeden cümlelere ayırır. */
fun String.sentences(): List<String> =
    split(Regex("(?<=[.!?…])\\s+|\\n+")).map(String::trim).filter(String::isNotEmpty)
