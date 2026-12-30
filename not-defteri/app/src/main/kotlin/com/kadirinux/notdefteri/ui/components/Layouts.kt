package com.kadirinux.notdefteri.ui.components

import androidx.compose.animation.core.Spring
import androidx.compose.animation.core.spring
import androidx.compose.animation.core.Animatable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawing
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.window.Dialog
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.Tone

@Composable
fun AppScreen(
    title: String,
    modifier: Modifier = Modifier,
    onBack: (() -> Unit)? = null,
    actions: @Composable RowScope.() -> Unit = {},
    bottomBar: @Composable () -> Unit = {},
    snackbar: SnackbarHostState? = null,
    content: @Composable (PaddingValues) -> Unit,
) {
    val colors = LocalAppColors.current
    Scaffold(
        modifier = modifier,
        containerColor = colors.canvas,
        contentColor = colors.ink,
        contentWindowInsets = WindowInsets.safeDrawing,
        snackbarHost = { snackbar?.let { SnackbarHost(it) } },
        bottomBar = bottomBar,
        topBar = {
            Row(
                Modifier.fillMaxWidth().safeTopPadding().padding(horizontal = Dimens.screenPadding, vertical = Dimens.gap),
                horizontalArrangement = Arrangement.spacedBy(Dimens.gap),
                verticalAlignment = Alignment.CenterVertically,
            ) {
                if (onBack != null) {
                    ChunkyIconButton(Icons.AutoMirrored.Rounded.ArrowBack, stringResource(R.string.back), onBack)
                }
                Text(
                    title,
                    Modifier.weight(1f).semantics { heading() },
                    style = MaterialTheme.typography.headlineSmall,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                )
                actions()
            }
        },
        content = content,
    )
}

@Composable
fun ChunkyDialog(
    title: String,
    onDismiss: () -> Unit,
    confirmText: String,
    onConfirm: () -> Unit,
    confirmTone: Tone = LocalAppColors.current.green,
    isConfirmEnabled: Boolean = true,
    content: @Composable ColumnScope.() -> Unit,
) {
    Dialog(onDismissRequest = onDismiss) {
        ChunkySurface(Modifier.fillMaxWidth().widthIn(max = 480.dp), shape = RoundedCornerShape(24.dp)) {
            Column(
                Modifier.padding(20.dp).verticalScroll(rememberScrollState()),
                verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
            ) {
                Text(title, style = MaterialTheme.typography.titleLarge, color = LocalAppColors.current.ink)
                content()
                Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                    ChunkyButton(stringResource(R.string.cancel), onDismiss, Modifier.weight(1f), tone = LocalAppColors.current.neutral)
                    ChunkyButton(confirmText, onConfirm, Modifier.weight(1f), tone = confirmTone, enabled = isConfirmEnabled)
                }
            }
        }
    }
}

@Composable
fun ConfirmDialog(title: String, message: String, confirmText: String, onConfirm: () -> Unit, onDismiss: () -> Unit) {
    ChunkyDialog(
        title = title,
        onDismiss = onDismiss,
        confirmText = confirmText,
        onConfirm = onConfirm,
        confirmTone = LocalAppColors.current.red,
    ) {
        Text(message, style = MaterialTheme.typography.bodyMedium, color = LocalAppColors.current.ink)
    }
}

/** Boş liste ekranı; öğe yaylı bir büyümeyle yerleşir. */
@Composable
fun EmptyState(icon: ImageVector, title: String, message: String, tone: Tone, modifier: Modifier = Modifier, action: @Composable () -> Unit = {}) {
    val scale = remember { Animatable(0.7f) }
    LaunchedEffect(Unit) { scale.animateTo(1f, spring(Spring.DampingRatioMediumBouncy, Spring.StiffnessMediumLow)) }
    Column(
        modifier.fillMaxSize().padding(32.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge, Alignment.CenterVertically),
    ) {
        ChunkySurface(
            Modifier.size(width = 88.dp, height = 94.dp).graphicsLayer { scaleX = scale.value; scaleY = scale.value },
            tone = tone,
            border = tone.lip,
            shape = RoundedCornerShape(28.dp),
            lip = 6.dp,
            contentAlignment = Alignment.Center,
        ) { Icon(icon, contentDescription = null, tint = tone.onFace, modifier = Modifier.size(44.dp)) }
        Text(title, style = MaterialTheme.typography.titleLarge, textAlign = TextAlign.Center)
        Text(message, style = MaterialTheme.typography.bodyMedium, color = LocalAppColors.current.inkSoft, textAlign = TextAlign.Center)
        action()
    }
}
