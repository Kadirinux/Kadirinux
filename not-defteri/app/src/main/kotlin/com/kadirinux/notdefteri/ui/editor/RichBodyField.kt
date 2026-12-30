package com.kadirinux.notdefteri.ui.editor

import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.gestures.waitForUpOrCancellation
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.SpanStyle
import androidx.compose.ui.text.TextLayoutResult
import androidx.compose.ui.text.buildAnnotatedString
import androidx.compose.ui.text.font.FontStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.text.input.OffsetMapping
import androidx.compose.ui.text.input.TextFieldValue
import androidx.compose.ui.text.input.TransformedText
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.text.style.TextDecoration
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.kadirinux.notdefteri.core.text.NoteLinks
import com.kadirinux.notdefteri.core.text.RichStyle
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.ui.theme.AppColors
import com.kadirinux.notdefteri.ui.theme.LocalAppColors

/**
 * Biçimli not gövdesi. Biçimler görsel dönüşümle uygulanır, onay kutuları metindeki ☐/☑ karakterinin
 * üzerine çizilir; metin düz kaldığı için klavye, seçim ve kopyalama sorunsuz çalışır.
 */
@Composable
fun RichBodyField(
    value: TextFieldValue,
    richText: RichText,
    onValueChange: (TextFieldValue) -> Unit,
    onToggleCheckbox: (Int) -> Unit,
    placeholder: String,
    modifier: Modifier = Modifier,
) {
    val colors = LocalAppColors.current
    val haptics = LocalHapticFeedback.current
    var layout by remember { mutableStateOf<TextLayoutResult?>(null) }
    val currentText by rememberUpdatedState(richText.text)
    val currentToggle by rememberUpdatedState(onToggleCheckbox)
    val transformation = remember(richText, colors) {
        val styled = richText.toAnnotatedString(colors)
        VisualTransformation { source ->
            // Klavye bir kare önde olabilir; uzunluk tutmuyorsa o kare biçimsiz gösterilir.
            TransformedText(if (styled.length == source.length) styled else source, OffsetMapping.Identity)
        }
    }
    val textStyle = MaterialTheme.typography.bodyLarge.copy(color = colors.ink)

    BasicTextField(
        value = value,
        onValueChange = onValueChange,
        modifier = modifier,
        textStyle = textStyle,
        cursorBrush = SolidColor(colors.blue.face),
        keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences),
        visualTransformation = transformation,
        onTextLayout = { layout = it },
        decorationBox = { innerField ->
            Box(
                Modifier
                    .drawBehind { layout?.let { drawCheckboxes(it, currentText, colors) } }
                    .pointerInput(Unit) {
                        awaitEachGesture {
                            val down = awaitFirstDown()
                            val offset = layout?.checkboxAt(currentText, down.position, CHECKBOX_TOUCH_WIDTH.toPx())
                                ?: return@awaitEachGesture
                            down.consume()
                            if (waitForUpOrCancellation() != null) {
                                haptics.performHapticFeedback(HapticFeedbackType.TextHandleMove)
                                currentToggle(offset)
                            }
                        }
                    },
            ) {
                if (value.text.isEmpty()) Text(placeholder, style = textStyle, color = colors.inkSoft)
                innerField()
            }
        },
    )
}

private val CHECKBOX_TOUCH_WIDTH = 44.dp

private fun RichText.toAnnotatedString(colors: AppColors): AnnotatedString = buildAnnotatedString {
    append(text)
    for (span in spans) {
        val end = span.end.coerceAtMost(text.length)
        if (span.start >= end) continue
        addStyle(
            when (span.style) {
                RichStyle.BOLD -> SpanStyle(fontWeight = FontWeight.Bold)
                RichStyle.ITALIC -> SpanStyle(fontStyle = FontStyle.Italic)
                RichStyle.HEADING -> SpanStyle(fontWeight = FontWeight.ExtraBold, fontSize = 22.sp)
            },
            span.start,
            end,
        )
    }
    forEachLine { start, end ->
        val isChecked = text.startsWith(RichText.CHECKED, start)
        // Karakterin kendisi görünmez; yerine kutu çizilir.
        if (isChecked || text.startsWith(RichText.UNCHECKED, start)) addStyle(SpanStyle(color = Color.Transparent), start, start + 1)
        if (isChecked) {
            addStyle(SpanStyle(color = colors.inkSoft, textDecoration = TextDecoration.LineThrough), start + RichText.CHECKED.length, end)
        }
    }
    for (link in NoteLinks.find(text)) {
        addStyle(SpanStyle(fontWeight = FontWeight.Bold, textDecoration = TextDecoration.Underline), link.range.first, link.range.last + 1)
    }
}

private inline fun RichText.forEachLine(block: (start: Int, end: Int) -> Unit) {
    var start = 0
    while (start <= text.length) {
        val end = text.indexOf('\n', start).let { if (it < 0) text.length else it }
        block(start, end)
        start = end + 1
    }
}

private fun String.isCheckboxLine(start: Int): Boolean =
    startsWith(RichText.UNCHECKED, start) || startsWith(RichText.CHECKED, start)

private fun TextLayoutResult.checkboxAt(text: String, position: Offset, touchWidth: Float): Int? {
    if (position.x > touchWidth || text.length != layoutInput.text.length) return null
    val line = getLineForVerticalPosition(position.y)
    if (position.y > getLineBottom(line)) return null
    val start = getLineStart(line)
    return start.takeIf { (it == 0 || text[it - 1] == '\n') && text.isCheckboxLine(it) }
}

private fun DrawScope.drawCheckboxes(layout: TextLayoutResult, text: String, colors: AppColors) {
    if (text.length != layout.layoutInput.text.length) return
    RichText(text).forEachLine { start, _ ->
        if (!text.isCheckboxLine(start)) return@forEachLine
        val glyph = layout.getBoundingBox(start)
        val side = minOf(20.dp.toPx(), glyph.height)
        val topLeft = Offset(glyph.left, glyph.center.y - side / 2)
        val isChecked = text.startsWith(RichText.CHECKED, start)
        val radius = CornerRadius(5.dp.toPx())
        val tone = colors.green
        // Kutunun da küçük bir dudağı var; bu, dokunulabilir olduğunu anlatır.
        drawRoundRect(if (isChecked) tone.lip else colors.lip, topLeft + Offset(0f, 2.dp.toPx()), Size(side, side), radius)
        drawRoundRect(if (isChecked) tone.face else colors.surface, topLeft, Size(side, side), radius)
        drawRoundRect(if (isChecked) tone.lip else colors.inkSoft, topLeft, Size(side, side), radius, style = Stroke(2.dp.toPx()))
        if (isChecked) {
            val stroke = 3.dp.toPx()
            val middle = topLeft + Offset(side * 0.43f, side * 0.7f)
            drawLine(tone.onFace, topLeft + Offset(side * 0.24f, side * 0.52f), middle, stroke, StrokeCap.Round)
            drawLine(tone.onFace, middle, topLeft + Offset(side * 0.77f, side * 0.3f), stroke, StrokeCap.Round)
        }
    }
}
