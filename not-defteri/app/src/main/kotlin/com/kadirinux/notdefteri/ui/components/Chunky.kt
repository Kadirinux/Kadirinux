package com.kadirinux.notdefteri.ui.components

import androidx.compose.animation.core.animateDpAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.combinedClickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.collectIsFocusedAsState
import androidx.compose.foundation.interaction.collectIsPressedAsState
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxScope
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.defaultMinSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawWithContent
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Shape
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.dp
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.Tone

private const val PRESS_MS = 80

/** Altında koyu dudak bulunan yüzey. Basılınca yüz dudağın içine çöker; bulanık gölge kullanılmaz. */
@Composable
fun ChunkySurface(
    modifier: Modifier = Modifier,
    tone: Tone = LocalAppColors.current.neutral,
    border: Color = LocalAppColors.current.border,
    shape: Shape = RoundedCornerShape(Dimens.corner),
    lip: Dp = Dimens.lip,
    enabled: Boolean = true,
    onClickLabel: String? = null,
    onClick: (() -> Unit)? = null,
    onLongClick: (() -> Unit)? = null,
    contentAlignment: Alignment = Alignment.TopStart,
    content: @Composable BoxScope.() -> Unit,
) {
    val colors = LocalAppColors.current
    val interaction = remember { MutableInteractionSource() }
    val isPressed by interaction.collectIsPressedAsState()
    val isFocused by interaction.collectIsFocusedAsState()
    // Devre dışı öğe çökük durur: durum yalnızca solukluk ile değil, derinlikle de anlatılır.
    val sink by animateDpAsState(if (isPressed || !enabled) lip else 0.dp, tween(PRESS_MS), label = "press")
    val clickable = if (onClick == null) Modifier else Modifier.combinedClickable(
        interactionSource = interaction,
        indication = null,
        enabled = enabled,
        role = Role.Button,
        onClickLabel = onClickLabel,
        onLongClick = onLongClick,
        onClick = onClick,
    )
    Box(modifier.then(clickable), propagateMinConstraints = true) {
        Box(Modifier.matchParentSize().padding(top = lip).background(if (enabled) tone.lip else colors.border, shape))
        Box(
            Modifier
                .padding(bottom = lip)
                .offset { IntOffset(0, sink.roundToPx()) }
                .clip(shape)
                .background(if (enabled) tone.face else colors.sunken)
                .border(Dimens.border, if (isFocused) colors.ink else border, shape),
            contentAlignment = contentAlignment,
            content = content,
        )
    }
}

@Composable
fun ChunkyButton(
    text: String,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    tone: Tone = LocalAppColors.current.green,
    icon: ImageVector? = null,
    enabled: Boolean = true,
) {
    val contentColor = if (enabled) tone.onFace else LocalAppColors.current.inkSoft
    ChunkySurface(
        modifier = modifier.defaultMinSize(minHeight = Dimens.touchTarget + Dimens.lip),
        tone = tone,
        border = if (tone == LocalAppColors.current.neutral) LocalAppColors.current.border else tone.lip,
        enabled = enabled,
        onClick = onClick,
        contentAlignment = Alignment.Center,
    ) {
        Row(
            Modifier.padding(horizontal = 18.dp, vertical = 10.dp),
            horizontalArrangement = Arrangement.spacedBy(Dimens.gap),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            if (icon != null) Icon(icon, contentDescription = null, tint = contentColor, modifier = Modifier.size(20.dp))
            Text(text, style = MaterialTheme.typography.labelLarge, color = contentColor)
        }
    }
}

@Composable
fun ChunkyIconButton(
    icon: ImageVector,
    description: String,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    tone: Tone = LocalAppColors.current.neutral,
    enabled: Boolean = true,
    size: Dp = Dimens.touchTarget,
) {
    ChunkySurface(
        modifier = modifier.size(width = size, height = size + Dimens.lip),
        tone = tone,
        border = if (tone == LocalAppColors.current.neutral) LocalAppColors.current.border else tone.lip,
        shape = RoundedCornerShape(size / 3),
        enabled = enabled,
        onClick = onClick,
        contentAlignment = Alignment.Center,
    ) {
        Icon(
            icon,
            contentDescription = description,
            tint = if (enabled) tone.onFace else LocalAppColors.current.inkSoft,
            modifier = Modifier.size(size / 2),
        )
    }
}

@Composable
fun ChunkyChip(
    text: String,
    isSelected: Boolean,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    icon: ImageVector? = null,
    selectedTone: Tone = LocalAppColors.current.blue,
    onLongClick: (() -> Unit)? = null,
) {
    val colors = LocalAppColors.current
    val tone = if (isSelected) selectedTone else colors.neutral
    ChunkySurface(
        modifier = modifier.defaultMinSize(minHeight = Dimens.touchTarget).semantics { selected = isSelected },
        tone = tone,
        border = if (isSelected) tone.lip else colors.border,
        shape = CircleShape,
        lip = 3.dp,
        onClick = onClick,
        onLongClick = onLongClick,
        contentAlignment = Alignment.Center,
    ) {
        Row(
            Modifier.padding(horizontal = 14.dp, vertical = 8.dp),
            horizontalArrangement = Arrangement.spacedBy(6.dp),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            if (icon != null) Icon(icon, contentDescription = null, tint = tone.onFace, modifier = Modifier.size(18.dp))
            Text(text, style = MaterialTheme.typography.labelMedium, color = tone.onFace, maxLines = 1, overflow = TextOverflow.Ellipsis)
        }
    }
}

/** Çökük giriş alanı. */
@Composable
fun ChunkyTextField(
    value: String,
    onValueChange: (String) -> Unit,
    placeholder: String,
    modifier: Modifier = Modifier,
    leadingIcon: ImageVector? = null,
    singleLine: Boolean = true,
    keyboardOptions: KeyboardOptions = KeyboardOptions.Default,
    keyboardActions: KeyboardActions = KeyboardActions.Default,
    visualTransformation: VisualTransformation = VisualTransformation.None,
    trailing: @Composable (() -> Unit)? = null,
) {
    val colors = LocalAppColors.current
    val interaction = remember { MutableInteractionSource() }
    val isFocused by interaction.collectIsFocusedAsState()
    val shape = RoundedCornerShape(Dimens.corner)
    val textStyle = MaterialTheme.typography.bodyLarge.copy(color = colors.ink)
    BasicTextField(
        value = value,
        onValueChange = onValueChange,
        modifier = modifier,
        singleLine = singleLine,
        textStyle = textStyle,
        cursorBrush = SolidColor(colors.blue.face),
        keyboardOptions = keyboardOptions,
        keyboardActions = keyboardActions,
        visualTransformation = visualTransformation,
        interactionSource = interaction,
        decorationBox = { field ->
            Row(
                Modifier
                    .fillMaxWidth()
                    .heightIn(min = Dimens.touchTarget)
                    .background(colors.sunken, shape)
                    .border(Dimens.border, if (isFocused) colors.blue.face else colors.border, shape)
                    .padding(PaddingValues(horizontal = 14.dp, vertical = 8.dp)),
                horizontalArrangement = Arrangement.spacedBy(10.dp),
                verticalAlignment = Alignment.CenterVertically,
            ) {
                if (leadingIcon != null) Icon(leadingIcon, contentDescription = null, tint = colors.inkSoft)
                Box(Modifier.weight(1f)) {
                    if (value.isEmpty()) Text(placeholder, style = textStyle, color = colors.inkSoft)
                    field()
                }
                trailing?.invoke()
            }
        },
    )
}

/** Kalın, hap biçimli ilerleme çubuğu. */
@Composable
fun ChunkyProgressBar(progress: Float, modifier: Modifier = Modifier, tone: Tone = LocalAppColors.current.green) {
    val colors = LocalAppColors.current
    Box(
        modifier
            .fillMaxWidth()
            .size(16.dp)
            .clip(CircleShape)
            .background(colors.sunken)
            .drawWithContent {
                val width = size.width * progress.coerceIn(0f, 1f)
                if (width > 0) {
                    val radius = CornerRadius(size.height / 2)
                    drawRoundRect(tone.face, size = Size(width, size.height), cornerRadius = radius)
                    // Üst kenardaki açık şerit, çubuğa dolgun bir görünüm verir.
                    val inset = size.height / 2
                    if (width > inset * 2) {
                        drawRoundRect(
                            Color.White.copy(alpha = 0.35f),
                            topLeft = Offset(inset, size.height * 0.22f),
                            size = Size(width - inset * 2, size.height * 0.2f),
                            cornerRadius = radius,
                        )
                    }
                }
            },
    )
}

/** Renk seçici kutucuğu. */
@Composable
fun ColorSwatch(tone: Tone, icon: ImageVector?, description: String, isSelected: Boolean, onClick: () -> Unit) {
    ChunkySurface(
        modifier = Modifier.size(width = Dimens.touchTarget, height = Dimens.touchTarget + Dimens.lip)
            .semantics { selected = isSelected; contentDescription = description },
        tone = tone,
        border = if (isSelected) LocalAppColors.current.ink else tone.lip,
        onClick = onClick,
        contentAlignment = Alignment.Center,
    ) { if (icon != null) Icon(icon, contentDescription = null, tint = tone.onFace) }
}
