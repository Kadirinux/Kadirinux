package com.kadirinux.notdefteri.ui.editor

import android.Manifest
import android.app.DatePickerDialog
import android.app.TimePickerDialog
import android.text.format.DateFormat
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.Label
import androidx.compose.material.icons.rounded.Alarm
import androidx.compose.material.icons.rounded.AttachFile
import androidx.compose.material.icons.rounded.AutoAwesome
import androidx.compose.material.icons.rounded.Delete
import androidx.compose.material.icons.rounded.Draw
import androidx.compose.material.icons.rounded.Folder
import androidx.compose.material.icons.rounded.Image
import androidx.compose.material.icons.rounded.KeyboardCommandKey
import androidx.compose.material.icons.rounded.Language
import androidx.compose.material.icons.rounded.Link
import androidx.compose.material.icons.rounded.Lock
import androidx.compose.material.icons.rounded.LockOpen
import androidx.compose.material.icons.rounded.Mic
import androidx.compose.material.icons.rounded.Palette
import androidx.compose.material.icons.rounded.PhotoCamera
import androidx.compose.material.icons.rounded.Place
import androidx.compose.material.icons.rounded.Save
import androidx.compose.material.icons.rounded.Schedule
import androidx.compose.material.icons.rounded.Share
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.export.NoteExporter
import com.kadirinux.notdefteri.core.nlu.DateTimeParser
import com.kadirinux.notdefteri.core.text.WebClip
import com.kadirinux.notdefteri.domain.usecase.displayTitle
import com.kadirinux.notdefteri.export.ExportFormat
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyChip
import com.kadirinux.notdefteri.ui.components.ChunkyDialog
import com.kadirinux.notdefteri.ui.components.ChunkyTextField
import com.kadirinux.notdefteri.ui.components.ColorPicker
import com.kadirinux.notdefteri.ui.components.formatDateTime
import com.kadirinux.notdefteri.ui.components.rememberNotificationPermissionRequest
import com.kadirinux.notdefteri.ui.components.rememberPermissionRequest
import com.kadirinux.notdefteri.ui.components.rememberText
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.Tone
import java.io.File
import java.time.LocalDateTime

enum class EditorSheet { Insert, Actions, Folder, Tags, Color, Reminder, WebClip, NoteLink, Share, Export, NeedsPin }

@Composable
fun EditorSheets(
    sheet: EditorSheet?,
    details: EditorDetails,
    viewModel: EditorViewModel,
    onChange: (EditorSheet?) -> Unit,
    onRecord: (Long) -> Unit,
    onDraw: (Long) -> Unit,
    onCommand: (Long) -> Unit,
    onSettings: () -> Unit,
) {
    val dismiss = { onChange(null) }
    when (sheet) {
        EditorSheet.Actions -> ActionsSheet(details, viewModel, onChange, onCommand)
        EditorSheet.Folder -> FolderDialog(details, viewModel, dismiss)
        EditorSheet.Tags -> TagDialog(details, viewModel, dismiss)
        EditorSheet.Color -> ColorDialog(details, viewModel, dismiss)
        EditorSheet.Reminder -> ReminderDialog(details, viewModel, dismiss)
        EditorSheet.WebClip -> WebClipDialog(viewModel, dismiss)
        EditorSheet.NoteLink -> NoteLinkDialog(details, viewModel, dismiss)
        EditorSheet.Share -> ShareSheet(viewModel, dismiss)
        EditorSheet.NeedsPin -> ChunkyDialog(
            stringResource(R.string.pin_required), dismiss, stringResource(R.string.settings), { dismiss(); onSettings() },
        ) { Text(stringResource(R.string.pin_required_message), style = MaterialTheme.typography.bodyMedium) }
        EditorSheet.Insert, EditorSheet.Export, null -> Unit
    }
    // Sonuç başlatıcıları, sayfa kapandıktan sonra da sonucu alabilsin diye her zaman ağaçta kalır.
    InsertSheet(sheet == EditorSheet.Insert, viewModel, onChange, onRecord, onDraw)
    ExportSheet(sheet == EditorSheet.Export, details, viewModel, dismiss)
    viewModel.summary?.let { sentences ->
        val heading = stringResource(R.string.summary)
        ChunkyDialog(heading, viewModel::closeSummary, stringResource(R.string.add_to_note), { viewModel.insertSummary(heading) }) {
            sentences.forEach { Text("• $it", style = MaterialTheme.typography.bodyMedium) }
            Text(stringResource(R.string.summary_hint), style = MaterialTheme.typography.bodySmall, color = LocalAppColors.current.inkSoft)
        }
    }
}

@Composable
private fun OptionSheet(title: String, onDismiss: () -> Unit, content: @Composable ColumnScope.() -> Unit) {
    ModalBottomSheet(onDismissRequest = onDismiss, containerColor = LocalAppColors.current.canvas) {
        Column(
            Modifier.fillMaxWidth().verticalScroll(rememberScrollState()).padding(Dimens.screenPadding),
            verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
        ) {
            Text(title, style = MaterialTheme.typography.titleLarge)
            content()
        }
    }
}

private class Option(val icon: ImageVector, val label: Int, val tone: Tone, val action: () -> Unit)

@Composable
private fun OptionGrid(options: List<Option>) {
    FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
        options.forEach { ChunkyButton(stringResource(it.label), it.action, icon = it.icon, tone = it.tone) }
    }
}

@Composable
private fun InsertSheet(
    isOpen: Boolean,
    viewModel: EditorViewModel,
    onChange: (EditorSheet?) -> Unit,
    onRecord: (Long) -> Unit,
    onDraw: (Long) -> Unit,
) {
    val colors = LocalAppColors.current
    // Kamera açıkken süreç ölebilir; dosya yolu bu yüzden kaydedilen durumda tutulur.
    var cameraPath by rememberSaveable { mutableStateOf<String?>(null) }
    val camera = rememberLauncherForActivityResult(ActivityResultContracts.TakePicture()) { isTaken ->
        cameraPath?.let { if (isTaken) viewModel.attachCameraPhoto(File(it)) }
        cameraPath = null
    }
    val gallery = rememberLauncherForActivityResult(ActivityResultContracts.PickMultipleVisualMedia(MAX_IMAGES)) { viewModel.attach(it) }
    val file = rememberLauncherForActivityResult(ActivityResultContracts.OpenMultipleDocuments()) { viewModel.attach(it) }
    val record = rememberPermissionRequest(Manifest.permission.RECORD_AUDIO) { isGranted -> if (isGranted) onRecord(viewModel.noteId) }
    val locate = rememberPermissionRequest(Manifest.permission.ACCESS_COARSE_LOCATION, Manifest.permission.ACCESS_FINE_LOCATION) { isGranted ->
        if (isGranted) viewModel.stampLocation()
    }
    if (!isOpen) return

    fun closing(action: () -> Unit): () -> Unit = { onChange(null); action() }
    OptionSheet(stringResource(R.string.insert), onDismiss = { onChange(null) }) {
        OptionGrid(
            listOf(
                Option(Icons.Rounded.PhotoCamera, R.string.take_photo, colors.blue, closing {
                    val target = viewModel.newCameraFile()
                    target.parentFile?.mkdirs()
                    cameraPath = target.path
                    camera.launch(viewModel.cameraUri(target))
                }),
                Option(Icons.Rounded.Image, R.string.gallery, colors.blue, closing {
                    gallery.launch(PickVisualMediaRequest(ActivityResultContracts.PickVisualMedia.ImageOnly))
                }),
                Option(Icons.Rounded.AttachFile, R.string.file, colors.blue, closing { file.launch(arrayOf("*/*")) }),
                Option(Icons.Rounded.Mic, R.string.voice_note, colors.red, closing(record)),
                Option(Icons.Rounded.Draw, R.string.drawing, colors.purple, closing { onDraw(viewModel.noteId) }),
                Option(Icons.Rounded.Alarm, R.string.reminder, colors.gold) { onChange(EditorSheet.Reminder) },
                Option(Icons.Rounded.Schedule, R.string.timestamp, colors.neutral, closing {
                    viewModel.insertText(formatDateTime(System.currentTimeMillis()))
                }),
                Option(Icons.Rounded.Place, R.string.location, colors.neutral, closing(locate)),
                Option(Icons.Rounded.Language, R.string.web_page, colors.neutral) { onChange(EditorSheet.WebClip) },
                Option(Icons.Rounded.Link, R.string.note_link, colors.neutral) { onChange(EditorSheet.NoteLink) },
            ),
        )
    }
}

@Composable
private fun ActionsSheet(details: EditorDetails, viewModel: EditorViewModel, onChange: (EditorSheet?) -> Unit, onCommand: (Long) -> Unit) {
    val colors = LocalAppColors.current
    val note = details.note ?: return
    val isPinConfigured by viewModel.isPinConfigured.collectAsStateWithLifecycle()
    fun closing(action: () -> Unit): () -> Unit = { onChange(null); action() }
    OptionSheet(stringResource(R.string.note_actions), onDismiss = { onChange(null) }) {
        OptionGrid(
            buildList {
                add(Option(Icons.Rounded.AutoAwesome, R.string.summarize, colors.gold, closing(viewModel::summarize)))
                add(Option(Icons.Rounded.KeyboardCommandKey, R.string.command, colors.blue, closing { onCommand(note.id) }))
                add(Option(Icons.Rounded.Palette, R.string.color, colors.purple) { onChange(EditorSheet.Color) })
                add(Option(Icons.Rounded.Folder, R.string.folder, colors.neutral) { onChange(EditorSheet.Folder) })
                add(Option(Icons.AutoMirrored.Rounded.Label, R.string.tags, colors.neutral) { onChange(EditorSheet.Tags) })
                add(
                    if (note.isLocked) Option(Icons.Rounded.LockOpen, R.string.unlock_note, colors.neutral, closing { viewModel.setLocked(false) })
                    else Option(Icons.Rounded.Lock, R.string.lock_note, colors.neutral) {
                        if (isPinConfigured) { viewModel.setLocked(true); onChange(null) } else onChange(EditorSheet.NeedsPin)
                    },
                )
                add(Option(Icons.Rounded.Share, R.string.share, colors.green) { onChange(EditorSheet.Share) })
                add(Option(Icons.Rounded.Save, R.string.export, colors.green) { onChange(EditorSheet.Export) })
                if (note.location != null) {
                    add(Option(Icons.Rounded.Place, R.string.remove_location, colors.neutral, closing { viewModel.removeLocation() }))
                }
                add(Option(Icons.Rounded.Delete, R.string.move_to_trash, colors.red, closing { viewModel.trash() }))
            },
        )
    }
}

@Composable
private fun ShareSheet(viewModel: EditorViewModel, onDismiss: () -> Unit) {
    OptionSheet(stringResource(R.string.share), onDismiss) {
        Text(stringResource(R.string.share_warning), style = MaterialTheme.typography.bodySmall)
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            ChunkyButton(stringResource(R.string.as_message), { onDismiss(); viewModel.shareText() })
            ExportFormat.entries.forEach { format ->
                ChunkyButton(format.label(), { onDismiss(); viewModel.shareFile(format) }, tone = LocalAppColors.current.neutral)
            }
        }
    }
}

@Composable
private fun ExportSheet(isOpen: Boolean, details: EditorDetails, viewModel: EditorViewModel, onDismiss: () -> Unit) {
    val launchers = ExportFormat.entries.associateWith { format ->
        rememberLauncherForActivityResult(ActivityResultContracts.CreateDocument(format.mimeType)) { uri ->
            uri?.let { viewModel.export(format, it) }
        }
    }
    if (!isOpen) return
    OptionSheet(stringResource(R.string.export), onDismiss) {
        Text(stringResource(R.string.export_warning), style = MaterialTheme.typography.bodySmall)
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            ExportFormat.entries.forEach { format ->
                ChunkyButton(format.label(), {
                    onDismiss()
                    launchers.getValue(format).launch(NoteExporter.fileName(details.note?.displayTitle().orEmpty(), format.extension))
                })
            }
        }
    }
}

private fun ExportFormat.label(): String = when (this) {
    ExportFormat.MARKDOWN -> "Markdown"
    ExportFormat.PDF -> "PDF"
    ExportFormat.TEXT -> "TXT"
    ExportFormat.JSON -> "JSON"
}

@Composable
private fun FolderDialog(details: EditorDetails, viewModel: EditorViewModel, onDismiss: () -> Unit) {
    var selected by remember { mutableStateOf(details.note?.folderId) }
    ChunkyDialog(stringResource(R.string.folder), onDismiss, stringResource(R.string.save), { viewModel.setFolder(selected); onDismiss() }) {
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            ChunkyChip(stringResource(R.string.no_folder), selected == null, { selected = null })
            details.folders.forEach { ChunkyChip(it.name, selected == it.id, { selected = it.id }, icon = Icons.Rounded.Folder) }
        }
        val name = rememberText()
        ChunkyTextField(name.value, { name.value = it.take(40) }, stringResource(R.string.new_folder))
        ChunkyButton(
            stringResource(R.string.create_and_move), { viewModel.moveToNewFolder(name.value); onDismiss() },
            enabled = name.value.isNotBlank(), tone = LocalAppColors.current.blue,
        )
    }
}

@Composable
private fun TagDialog(details: EditorDetails, viewModel: EditorViewModel, onDismiss: () -> Unit) {
    val name = rememberText()
    ChunkyDialog(
        stringResource(R.string.tags), onDismiss, stringResource(R.string.add),
        { viewModel.addTag(name.value); name.value = "" }, isConfirmEnabled = name.value.isNotBlank(),
    ) {
        ChunkyTextField(name.value, { name.value = it.take(40) }, stringResource(R.string.tag_name), Modifier.testTag("tag_name"))
        val tags = details.note?.tags.orEmpty()
        if (tags.isNotEmpty()) {
            Text(stringResource(R.string.tap_to_remove), style = MaterialTheme.typography.bodySmall)
            FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                tags.forEach { tag -> ChunkyChip("#${tag.name}", isSelected = true, onClick = { viewModel.removeTag(tag.id) }) }
            }
        }
    }
}

@Composable
private fun ColorDialog(details: EditorDetails, viewModel: EditorViewModel, onDismiss: () -> Unit) {
    val note = details.note ?: return
    var selected by remember { mutableStateOf(note.color) }
    ChunkyDialog(stringResource(R.string.color), onDismiss, stringResource(R.string.save), { viewModel.setColor(selected); onDismiss() }) {
        ColorPicker(selected, onSelect = { selected = it })
    }
}

/** Zaman hem doğal dille yazılabilir hem de takvimden seçilebilir. */
@Composable
private fun ReminderDialog(details: EditorDetails, viewModel: EditorViewModel, onDismiss: () -> Unit) {
    val context = LocalContext.current
    val title = rememberText(details.note?.displayTitle().orEmpty())
    val phrase = rememberText()
    var picked by remember { mutableStateOf<LocalDateTime?>(null) }
    val now = remember { LocalDateTime.now() }
    val at = picked ?: DateTimeParser.parse(phrase.value, now)?.dateTime
    val isValid = at != null && at.isAfter(LocalDateTime.now()) && title.value.isNotBlank()
    val create = rememberNotificationPermissionRequest {
        at?.let { viewModel.createReminder(title.value.trim(), it.toMillis()) }
        onDismiss()
    }
    ChunkyDialog(stringResource(R.string.reminder), onDismiss, stringResource(R.string.set_reminder), create, isConfirmEnabled = isValid) {
        ChunkyTextField(title.value, { title.value = it.take(120) }, stringResource(R.string.reminder_title))
        ChunkyTextField(phrase.value, { phrase.value = it; picked = null }, stringResource(R.string.reminder_when_hint))
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            for (label in listOf(R.string.in_one_hour, R.string.tomorrow_morning, R.string.tomorrow_evening)) {
                val text = stringResource(label)
                ChunkyChip(text, isSelected = phrase.value == text && picked == null, onClick = { phrase.value = text; picked = null })
            }
        }
        ChunkyButton(stringResource(R.string.pick_date_time), {
            val initial = at ?: now.plusHours(1)
            DatePickerDialog(context, { _, year, month, day ->
                TimePickerDialog(context, { _, hour, minute ->
                    picked = LocalDateTime.of(year, month + 1, day, hour, minute)
                }, initial.hour, initial.minute, DateFormat.is24HourFormat(context)).show()
            }, initial.year, initial.monthValue - 1, initial.dayOfMonth).show()
        }, tone = LocalAppColors.current.neutral, icon = Icons.Rounded.Schedule)
        val status = when {
            at == null -> stringResource(R.string.reminder_no_time)
            !at.isAfter(now) -> stringResource(R.string.reminder_in_past)
            else -> formatDateTime(at.toMillis())
        }
        Text(status, style = MaterialTheme.typography.titleSmall)
    }
}

@Composable
private fun WebClipDialog(viewModel: EditorViewModel, onDismiss: () -> Unit) {
    val url = rememberText()
    val title = rememberText()
    val summary = rememberText()
    val isUrl = url.value.trim().let { it.startsWith("https://") || it.startsWith("http://") } && ' ' !in url.value.trim()
    ChunkyDialog(
        stringResource(R.string.web_page), onDismiss, stringResource(R.string.add),
        { viewModel.insertWebClip(WebClip(url.value.trim(), title.value.trim(), summary.value.trim())); onDismiss() }, isConfirmEnabled = isUrl,
    ) {
        Text(stringResource(R.string.web_clip_hint), style = MaterialTheme.typography.bodySmall)
        ChunkyTextField(url.value, { url.value = it }, "https://")
        ChunkyTextField(title.value, { title.value = it }, stringResource(R.string.title_hint))
        ChunkyTextField(summary.value, { summary.value = it }, stringResource(R.string.summary), singleLine = false)
    }
}

@Composable
private fun NoteLinkDialog(details: EditorDetails, viewModel: EditorViewModel, onDismiss: () -> Unit) {
    val query = rememberText()
    ChunkyDialog(
        stringResource(R.string.note_link), onDismiss, stringResource(R.string.add),
        { viewModel.insertText("[[${query.value.trim()}]]"); onDismiss() }, isConfirmEnabled = query.value.isNotBlank(),
    ) {
        Text(stringResource(R.string.note_link_hint), style = MaterialTheme.typography.bodySmall)
        ChunkyTextField(query.value, { query.value = it.filterNot { char -> char in "[]" } }, stringResource(R.string.note_title))
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            details.otherNotes.map { it.displayTitle() }.filter { it.isNotBlank() && it.contains(query.value, ignoreCase = true) }
                .distinct().take(MAX_LINK_SUGGESTIONS).forEach { ChunkyChip(it, isSelected = it == query.value, onClick = { query.value = it }) }
        }
    }
}

private const val MAX_IMAGES = 20
private const val MAX_LINK_SUGGESTIONS = 8
