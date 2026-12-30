package com.kadirinux.notdefteri.ui.theme

import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Typography
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.sp
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.data.settings.ThemeMode

val Nunito = FontFamily(
    Font(R.font.nunito_regular, FontWeight.Normal),
    Font(R.font.nunito_italic, FontWeight.Normal, FontStyle.Italic),
    Font(R.font.nunito_bold, FontWeight.Bold),
    Font(R.font.nunito_bold_italic, FontWeight.Bold, FontStyle.Italic),
    Font(R.font.nunito_extrabold, FontWeight.ExtraBold),
)

private fun style(size: Int, lineHeight: Int, weight: FontWeight) =
    TextStyle(fontFamily = Nunito, fontSize = size.sp, lineHeight = lineHeight.sp, fontWeight = weight)

private val AppTypography = Typography(
    displaySmall = style(32, 38, FontWeight.ExtraBold),
    headlineMedium = style(26, 32, FontWeight.ExtraBold),
    headlineSmall = style(22, 28, FontWeight.ExtraBold),
    titleLarge = style(20, 26, FontWeight.ExtraBold),
    titleMedium = style(17, 23, FontWeight.ExtraBold),
    titleSmall = style(15, 20, FontWeight.Bold),
    bodyLarge = style(17, 26, FontWeight.Normal),
    bodyMedium = style(15, 21, FontWeight.Normal),
    bodySmall = style(13, 18, FontWeight.Normal),
    labelLarge = style(15, 20, FontWeight.ExtraBold),
    labelMedium = style(13, 17, FontWeight.Bold),
    labelSmall = style(12, 16, FontWeight.Bold),
)

/** Sayaçlarda rakam genişliği sabit kalsın, metin titremesin. */
val TextStyle.tabular: TextStyle get() = copy(fontFeatureSettings = "tnum")

@Composable
fun NotDefteriTheme(mode: ThemeMode, content: @Composable () -> Unit) {
    val isDark = when (mode) {
        ThemeMode.SYSTEM -> isSystemInDarkTheme()
        ThemeMode.LIGHT -> false
        ThemeMode.DARK -> true
    }
    val colors = if (isDark) DarkColors else LightColors
    val base = if (isDark) darkColorScheme() else lightColorScheme()
    // Menü ve tarih seçici gibi hazır Material bileşenleri de aynı token'ları kullansın.
    val scheme = base.copy(
        primary = colors.green.face,
        onPrimary = colors.green.onFace,
        primaryContainer = colors.green.tint,
        onPrimaryContainer = colors.ink,
        secondary = colors.blue.face,
        onSecondary = colors.blue.onFace,
        secondaryContainer = colors.blue.tint,
        onSecondaryContainer = colors.ink,
        tertiary = colors.gold.face,
        onTertiary = colors.gold.onFace,
        tertiaryContainer = colors.gold.tint,
        onTertiaryContainer = colors.ink,
        error = colors.red.face,
        onError = colors.red.onFace,
        background = colors.canvas,
        onBackground = colors.ink,
        surface = colors.surface,
        onSurface = colors.ink,
        surfaceVariant = colors.sunken,
        onSurfaceVariant = colors.inkSoft,
        surfaceContainerLowest = colors.surface,
        surfaceContainerLow = colors.surface,
        surfaceContainer = colors.surface,
        surfaceContainerHigh = colors.surface,
        surfaceContainerHighest = colors.sunken,
        outline = colors.border,
        outlineVariant = colors.border,
    )
    CompositionLocalProvider(LocalAppColors provides colors) {
        MaterialTheme(colorScheme = scheme, typography = AppTypography, content = content)
    }
}
