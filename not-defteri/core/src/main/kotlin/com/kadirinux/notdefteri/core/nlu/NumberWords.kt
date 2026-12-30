package com.kadirinux.notdefteri.core.nlu

/** Ses tanımanın yazıyla verdiği sayılar ("on beş") için çözümleyici. Girdi sadeleştirilmiş olmalıdır. */
internal object NumberWords {
    private val UNITS = mapOf(
        "sifir" to 0, "bir" to 1, "iki" to 2, "uc" to 3, "dort" to 4, "dord" to 4, "bes" to 5,
        "alti" to 6, "yedi" to 7, "sekiz" to 8, "dokuz" to 9,
    )
    private val TENS = mapOf("on" to 10, "yirmi" to 20, "otuz" to 30, "kirk" to 40, "elli" to 50)
    private val UNIT_PATTERN = UNITS.keys.filter { it != "sifir" }.joinToString("|")

    /** 0-59 arası sayılar; uzun biçimler ("on beş") kısa olandan ("on") önce denenir. */
    val PATTERN: String = "(?:${TENS.keys.joinToString("|")})(?: (?:$UNIT_PATTERN))?|sifir|$UNIT_PATTERN"
    val HOUR_PATTERN: String = "yirmi (?:bir|iki|uc)|yirmi|on(?: (?:$UNIT_PATTERN))?|sifir|$UNIT_PATTERN"
    val MINUTE_PATTERN: String = "(?:${TENS.keys.joinToString("|")})(?: (?:$UNIT_PATTERN))?|bes"

    fun parse(value: String): Int? {
        val parts = value.trim().split(' ')
        return when (parts.size) {
            1 -> TENS[parts[0]] ?: UNITS[parts[0]]
            2 -> {
                val tens = TENS[parts[0]] ?: return null
                val unit = UNITS[parts[1]] ?: return null
                tens + unit
            }
            else -> null
        }
    }
}
