package com.kadirinux.notdefteri.ui.editor

import android.Manifest
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.core.MutableTransitionState
import androidx.compose.animation.core.Spring
import androidx.compose.animation.core.spring
import androidx.compose.animation.scaleIn
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.InsertDriveFile
import androidx.compose.material.icons.automirrored.rounded.Label
import androidx.compose.material.icons.automirrored.rounded.OpenInNew
import androidx.compose.material.icons.rounded.Alarm
import androidx.compose.material.icons.rounded.Checklist
import androidx.compose.material.icons.rounded.Close
import androidx.compose.material.icons.rounded.Delete
import androidx.compose.material.icons.rounded.Pause
import androidx.compose.material.icons.rounded.Person
import androidx.compose.material.icons.rounded.PlayArrow
import androidx.compose.material.icons.rounded.RecordVoiceOver
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Slider
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.nlu.NoteSuggestion
import com.kadirinux.notdefteri.domain.model.Attachment
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.speech.PlaybackState
import com.kadirinux.notdefteri.ui.components.AttachmentImage
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyDialog
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.ConfirmDialog
import com.kadirinux.notdefteri.ui.components.formatDuration
import com.kadirinux.notdefteri.ui.components.rememberNotificationPermissionRequest
import com.kadirinux.notdefteri.ui.components.rememberPermissionRequest
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.tabular
import java.time.format.DateTimeFormatter
import java.time.format.FormatStyle

/** Notun cihaz üzerindeki analizinden çıkan öneriler. */
@Composable
fun SuggestionList(
    suggestions: List<NoteSuggestion>,
    onAccept: (NoteSuggestion) -> Unit,
    onDismiss: (NoteSuggestion) -> Unit,
    onCalendar: (title: String, atMillis: Long) -> Unit,
) {
    Column(verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
        suggestions.forEach { suggestion ->
            key(suggestion.key) {
                val visibility = remember { MutableTransitionState(false).apply { targetState = true } }
                AnimatedVisibility(visibility, enter = scaleIn(spring(Spring.DampingRatioMediumBouncy), initialScale = 0.85f)) {
                    SuggestionCard(suggestion, onAccept, onDismiss, onCalendar)
                }
            }
        }
    }
}

@Composable
private fun SuggestionCard(
    suggestion: NoteSuggestion,
    onAccept: (NoteSuggestion) -> Unit,
    onDismiss: (NoteSuggestion) -> Unit,
    onCalendar: (String, Long) -> Unit,
) {
    val colors = LocalAppColors.current
    val accept = rememberNotificationPermissionRequest { onAccept(suggestion) }
    val addToCalendar = rememberPermissionRequest(Manifest.permission.READ_CALENDAR, Manifest.permission.WRITE_CALENDAR) { isGranted ->
        if (isGranted && suggestion is NoteSuggestion.Reminder) onCalendar(suggestion.title, suggestion.at.toMillis())
    }
    val icon = when (suggestion) {
        is NoteSuggestion.Reminder -> Icons.Rounded.Alarm
        is NoteSuggestion.Checklist -> Icons.Rounded.Checklist
        is NoteSuggestion.Person -> Icons.Rounded.Person
        is NoteSuggestion.Tag -> Icons.AutoMirrored.Rounded.Label
    }
    val (text, action) = when (suggestion) {
        is NoteSuggestion.Reminder -> {
            val time = DateTimeFormatter.ofLocalizedTime(FormatStyle.SHORT).format(suggestion.at)
            val date = DateTimeFormatter.ofLocalizedDate(FormatStyle.MEDIUM).format(suggestion.at)
            stringResource(R.string.suggest_reminder, date, time) to stringResource(R.string.set_reminder)
        }
        is NoteSuggestion.Checklist ->
            stringResource(R.string.suggest_checklist, suggestion.lines.size) to stringResource(R.string.convert)
        is NoteSuggestion.Person -> stringResource(R.string.suggest_person, suggestion.name) to stringResource(R.string.add)
        is NoteSuggestion.Tag -> stringResource(R.string.suggest_tag, suggestion.name) to stringResource(R.string.add)
    }
    ChunkySurface(
        Modifier.fillMaxWidth().testTag("suggestion"),
        tone = colors.gold.copy(face = colors.gold.tint, onFace = colors.ink), border = colors.gold.face,
    ) {
        Column(Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                Icon(icon, contentDescription = null, tint = colors.ink)
                Text(text, Modifier.weight(1f), style = MaterialTheme.typography.titleSmall, color = colors.ink)
                ChunkyIconButton(Icons.Rounded.Close, stringResource(R.string.dismiss), { onDismiss(suggestion) })
            }
            Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                val isReminder = suggestion is NoteSuggestion.Reminder
                // Bildirim izni yalnızca hatırlatıcı kurulurken gerekir.
                ChunkyButton(action, { if (isReminder) accept() else onAccept(suggestion) }, tone = colors.gold)
                if (isReminder) ChunkyButton(stringResource(R.string.add_to_calendar), addToCalendar, tone = colors.neutral)
            }
        }
    }
}

@Composable
fun AttachmentList(
    attachments: List<Attachment>,
    playback: PlaybackState,
    onOpen: (Attachment) -> Unit,
    onPlay: (Attachment) -> Unit,
    onSeek: (Long) -> Unit,
    onTranscript: (Attachment) -> Unit,
    onDelete: (Attachment) -> Unit,
) {
    var opened by remember { mutableStateOf<Attachment?>(null) }
    var pendingDelete by remember { mutableStateOf<Attachment?>(null) }
    val images = attachments.filter { it.kind == AttachmentKind.IMAGE || it.kind == AttachmentKind.DRAWING }
    if (images.isNotEmpty()) {
        Row(Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            images.forEach { image ->
                AttachmentImage(image, Modifier.width(140.dp).clickable { opened = image }, maxHeight = 140.dp)
            }
        }
    }
    attachments.filter { it.kind == AttachmentKind.AUDIO }.forEach { audio ->
        AudioRow(audio, playback, onPlay, onSeek, onTranscript, onDelete = { pendingDelete = audio })
    }
    attachments.filter { it.kind == AttachmentKind.FILE }.forEach { file ->
        FileRow(file, onOpen, onDelete = { pendingDelete = file })
    }

    opened?.let { image ->
        ChunkyDialog(image.displayName, { opened = null }, stringResource(R.string.open_externally), { onOpen(image); opened = null }) {
            AttachmentImage(image, Modifier.fillMaxWidth(), maxHeight = 360.dp, maxSizePx = 1600, contentScale = ContentScale.Fit)
            ChunkyButton(
                stringResource(R.string.delete), { pendingDelete = image; opened = null },
                tone = LocalAppColors.current.red, icon = Icons.Rounded.Delete,
            )
        }
    }
    pendingDelete?.let { attachment ->
        ConfirmDialog(
            stringResource(R.string.delete_attachment), stringResource(R.string.delete_attachment_message, attachment.displayName),
            stringResource(R.string.delete), onConfirm = { onDelete(attachment); pendingDelete = null }, onDismiss = { pendingDelete = null },
        )
    }
}

@Composable
private fun AudioRow(
    audio: Attachment,
    playback: PlaybackState,
    onPlay: (Attachment) -> Unit,
    onSeek: (Long) -> Unit,
    onTranscript: (Attachment) -> Unit,
    onDelete: () -> Unit,
) {
    val colors = LocalAppColors.current
    val isCurrent = playback.attachmentId == audio.id
    val isPlaying = isCurrent && playback.isPlaying
    val position = if (isCurrent) playback.positionMs else 0
    ChunkySurface(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(12.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
                ChunkyIconButton(
                    if (isPlaying) Icons.Rounded.Pause else Icons.Rounded.PlayArrow,
                    stringResource(if (isPlaying) R.string.pause else R.string.play), { onPlay(audio) }, tone = colors.blue,
                )
                Column(Modifier.weight(1f)) {
                    Text(audio.displayName, style = MaterialTheme.typography.titleSmall, maxLines = 1, overflow = TextOverflow.Ellipsis)
                    Text(
                        "${formatDuration(position)} / ${formatDuration(audio.durationMs)}",
                        style = MaterialTheme.typography.bodySmall.tabular, color = colors.inkSoft,
                    )
                }
                ChunkyIconButton(Icons.Rounded.RecordVoiceOver, stringResource(R.string.transcript), { onTranscript(audio) }, tone = colors.purple)
                ChunkyIconButton(Icons.Rounded.Delete, stringResource(R.string.delete), onDelete)
            }
            if (isCurrent && audio.durationMs > 0) {
                Slider(position.toFloat(), { onSeek(it.toLong()) }, valueRange = 0f..audio.durationMs.toFloat())
            }
        }
    }
}

@Composable
private fun FileRow(file: Attachment, onOpen: (Attachment) -> Unit, onDelete: () -> Unit) {
    ChunkySurface(Modifier.fillMaxWidth()) {
        Row(
            Modifier.padding(12.dp), verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
        ) {
            Icon(Icons.AutoMirrored.Rounded.InsertDriveFile, contentDescription = null)
            Box(Modifier.weight(1f)) {
                Text(file.displayName, style = MaterialTheme.typography.titleSmall, maxLines = 2, overflow = TextOverflow.Ellipsis)
            }
            ChunkyIconButton(Icons.AutoMirrored.Rounded.OpenInNew, stringResource(R.string.open_externally), { onOpen(file) })
            ChunkyIconButton(Icons.Rounded.Delete, stringResource(R.string.delete), onDelete)
        }
    }
}
