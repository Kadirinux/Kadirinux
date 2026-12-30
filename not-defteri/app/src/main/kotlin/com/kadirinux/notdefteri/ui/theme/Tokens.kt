package com.kadirinux.notdefteri.ui.theme

import androidx.compose.runtime.Immutable
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import com.kadirinux.notdefteri.domain.model.NoteColor

/** Dokunulabilir bir yüzeyin rengi: üst yüz, altındaki koyu dudak ve yüzün üzerindeki metin. */
@Immutable
data class Tone(val face: Color, val lip: Color, val onFace: Color, val tint: Color)

/** Uygulamadaki tüm renkler yalnızca burada tanımlanır. */
@Immutable
data class AppColors(
    val canvas: Color,
    val surface: Color,
    val sunken: Color,
    val border: Color,
    val lip: Color,
    val ink: Color,
    val inkSoft: Color,
    val neutral: Tone,
    val green: Tone,
    val blue: Tone,
    val gold: Tone,
    val orange: Tone,
    val red: Tone,
    val purple: Tone,
    val isDark: Boolean,
) {
    fun tone(color: NoteColor): Tone = when (color) {
        NoteColor.NONE -> neutral
        NoteColor.GREEN -> green
        NoteColor.BLUE -> blue
        NoteColor.GOLD -> gold
        NoteColor.ORANGE -> orange
        NoteColor.RED -> red
        NoteColor.PURPLE -> purple
    }
}

// Canlı yüzlerde beyaz metin WCAG AA'yı geçmiyor (yeşilde ~2:1); bu yüzden koyu mürekkep kullanılır.
private val OnVivid = Color(0xFF262626)

private fun vivid(face: Long, lip: Long, tint: Long) = Tone(Color(face), Color(lip), OnVivid, Color(tint))

val LightColors = AppColors(
    canvas = Color(0xFFFAF9F5),
    surface = Color(0xFFFFFFFF),
    sunken = Color(0xFFF0EFEA),
    border = Color(0xFFE2DFD7),
    lip = Color(0xFFD3CFC4),
    ink = Color(0xFF3C3C3C),
    inkSoft = Color(0xFF6B6B6B),
    neutral = Tone(Color(0xFFFFFFFF), Color(0xFFD3CFC4), Color(0xFF3C3C3C), Color(0xFFFFFFFF)),
    green = vivid(0xFF58CC02, 0xFF46A302, 0xFFEAF8DC),
    blue = vivid(0xFF1CB0F6, 0xFF1899D6, 0xFFDFF3FD),
    gold = vivid(0xFFFFC800, 0xFFE5A400, 0xFFFFF5D1),
    orange = vivid(0xFFFF9600, 0xFFE07B00, 0xFFFFEBD1),
    red = vivid(0xFFFF4B4B, 0xFFEA2B2B, 0xFFFFE3E1),
    purple = vivid(0xFFCE82FF, 0xFFA560E8, 0xFFF6E8FF),
    isDark = false,
)

val DarkColors = AppColors(
    canvas = Color(0xFF1F1D1A),
    surface = Color(0xFF2B2824),
    sunken = Color(0xFF171513),
    border = Color(0xFF4A453E),
    lip = Color(0xFF12100E),
    ink = Color(0xFFF2EEE6),
    inkSoft = Color(0xFFBDB5A9),
    neutral = Tone(Color(0xFF2B2824), Color(0xFF12100E), Color(0xFFF2EEE6), Color(0xFF2B2824)),
    green = vivid(0xFF58CC02, 0xFF3B8A02, 0xFF26351A),
    blue = vivid(0xFF1CB0F6, 0xFF137AAB, 0xFF1B323D),
    gold = vivid(0xFFFFC800, 0xFFB88400, 0xFF3A331A),
    orange = vivid(0xFFFF9600, 0xFFB36300, 0xFF3B2D1A),
    red = vivid(0xFFFF6B6B, 0xFFC23A3A, 0xFF3D2523),
    purple = vivid(0xFFCE82FF, 0xFF8A50C2, 0xFF33273D),
    isDark = true,
)

val LocalAppColors = staticCompositionLocalOf { LightColors }

object Dimens {
    val lip = 4.dp
    val border = 2.dp
    val corner = 16.dp
    val touchTarget = 48.dp
    val gap = 8.dp
    val gapLarge = 12.dp
    val screenPadding = 16.dp
}
