package com.kadirinux.notdefteri.ui.home

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.AttachFile
import androidx.compose.material.icons.rounded.Lock
import androidx.compose.material.icons.rounded.Mic
import androidx.compose.material.icons.rounded.PushPin
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.text.checklistProgress
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.usecase.displayTitle
import com.kadirinux.notdefteri.ui.components.AttachmentImage
import com.kadirinux.notdefteri.ui.components.ChunkyProgressBar
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.formatShortDate
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors

@Composable
fun NoteCard(note: Note, onClick: () -> Unit, onLongClick: () -> Unit, modifier: Modifier = Modifier) {
    val colors = LocalAppColors.current
    val tone = colors.tone(note.color)
    val isColored = note.color != NoteColor.NONE
    ChunkySurface(
        modifier = modifier.fillMaxWidth(),
        tone = tone.copy(face = tone.tint, onFace = colors.ink),
        border = if (isColored) tone.face else colors.border,
        onClick = onClick,
        onLongClick = onLongClick,
    ) {
        Column(Modifier.fillMaxWidth().padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            val image = note.attachments.firstOrNull { it.kind == AttachmentKind.IMAGE || it.kind == AttachmentKind.DRAWING }
            if (image != null && !note.isLocked) AttachmentImage(image, Modifier.fillMaxWidth(), maxHeight = 120.dp)
            Text(
                note.displayTitle().ifEmpty { stringResource(R.string.untitled) },
                style = MaterialTheme.typography.titleMedium, color = colors.ink, maxLines = 2, overflow = TextOverflow.Ellipsis,
            )
            NotePreview(note)
            if (note.tags.isNotEmpty()) {
                Text(
                    note.tags.joinToString(" ") { "#${it.name}" },
                    style = MaterialTheme.typography.labelSmall, color = colors.inkSoft, maxLines = 1, overflow = TextOverflow.Ellipsis,
                )
            }
            CardFooter(note)
        }
    }
}

@Composable
private fun NotePreview(note: Note) {
    val colors = LocalAppColors.current
    if (note.isLocked) {
        Text(stringResource(R.string.locked_content), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
        return
    }
    // Başlıksız notta ilk satır zaten başlık olarak gösterilir.
    val preview = if (note.title.isBlank()) note.body.text.trimStart().substringAfter('\n', "") else note.body.text
    if (preview.isNotBlank()) {
        Text(preview.trim(), style = MaterialTheme.typography.bodySmall, color = colors.ink, maxLines = 6, overflow = TextOverflow.Ellipsis)
    }
    val progress = note.body.checklistProgress()
    if (progress.total > 0) {
        ChunkyProgressBar(progress.done.toFloat() / progress.total)
        Text(
            stringResource(R.string.checklist_progress, progress.done, progress.total),
            style = MaterialTheme.typography.labelSmall, color = colors.inkSoft,
        )
    }
}

@Composable
private fun CardFooter(note: Note) {
    val colors = LocalAppColors.current
    Row(horizontalArrangement = Arrangement.spacedBy(6.dp), verticalAlignment = Alignment.CenterVertically) {
        Text(formatShortDate(note.updatedAt), Modifier.weight(1f), style = MaterialTheme.typography.labelSmall, color = colors.inkSoft)
        if (note.attachments.any { it.kind == AttachmentKind.AUDIO }) Badge(Icons.Rounded.Mic, R.string.has_audio)
        if (note.attachments.any { it.kind == AttachmentKind.FILE }) Badge(Icons.Rounded.AttachFile, R.string.has_file)
        if (note.isLocked) Badge(Icons.Rounded.Lock, R.string.locked_note)
        if (note.isPinned) Badge(Icons.Rounded.PushPin, R.string.pinned)
    }
}

@Composable
private fun Badge(icon: ImageVector, description: Int) =
    Icon(icon, stringResource(description), Modifier.size(Dimens.screenPadding), tint = LocalAppColors.current.inkSoft)
