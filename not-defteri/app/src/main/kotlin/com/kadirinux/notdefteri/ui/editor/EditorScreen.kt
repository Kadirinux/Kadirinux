package com.kadirinux.notdefteri.ui.editor

import android.content.ActivityNotFoundException
import androidx.compose.foundation.background
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.defaultMinSize
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.FormatListBulleted
import androidx.compose.material.icons.automirrored.rounded.Redo
import androidx.compose.material.icons.automirrored.rounded.Undo
import androidx.compose.material.icons.rounded.Add
import androidx.compose.material.icons.rounded.Alarm
import androidx.compose.material.icons.rounded.Checklist
import androidx.compose.material.icons.rounded.Close
import androidx.compose.material.icons.rounded.Folder
import androidx.compose.material.icons.rounded.FormatBold
import androidx.compose.material.icons.rounded.FormatItalic
import androidx.compose.material.icons.rounded.Link
import androidx.compose.material.icons.rounded.MoreVert
import androidx.compose.material.icons.rounded.PushPin
import androidx.compose.material.icons.rounded.Title
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.SnackbarResult
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalResources
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LifecycleEventEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.text.NoteLinks
import com.kadirinux.notdefteri.core.text.RichStyle
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.usecase.displayTitle
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyChip
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.formatDateTime
import com.kadirinux.notdefteri.ui.components.safeBottomPadding
import com.kadirinux.notdefteri.ui.lock.PinGate
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import java.util.Locale

@Composable
fun EditorScreen(
    onBack: () -> Unit,
    onOpenNote: (Long) -> Unit,
    onRecord: (Long) -> Unit,
    onDraw: (Long) -> Unit,
    onTranscript: (Long) -> Unit,
    onCommand: (Long) -> Unit,
    onSettings: () -> Unit,
    viewModel: EditorViewModel = hiltViewModel(),
) {
    val details by viewModel.details.collectAsStateWithLifecycle()
    val playback by viewModel.playback.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    var sheet by remember { mutableStateOf<EditorSheet?>(null) }
    val colors = LocalAppColors.current

    LifecycleEventEffect(Lifecycle.Event.ON_STOP) { viewModel.flush() }
    EditorEvents(viewModel, snackbar, onBack, onOpenNote)

    if (viewModel.isConcealed) {
        PinGate(onUnlocked = viewModel::reveal, onCancel = onBack)
        return
    }

    AppScreen(
        title = "",
        onBack = onBack,
        snackbar = snackbar,
        actions = {
            ChunkyIconButton(Icons.AutoMirrored.Rounded.Undo, stringResource(R.string.undo), viewModel::undo, enabled = viewModel.canUndo)
            ChunkyIconButton(Icons.AutoMirrored.Rounded.Redo, stringResource(R.string.redo), viewModel::redo, enabled = viewModel.canRedo)
            val isPinned = details.note?.isPinned == true
            ChunkyIconButton(
                Icons.Rounded.PushPin, stringResource(if (isPinned) R.string.unpin else R.string.pin), { viewModel.togglePin() },
                tone = if (isPinned) colors.gold else colors.neutral,
            )
            ChunkyIconButton(
                Icons.Rounded.MoreVert, stringResource(R.string.note_actions), { sheet = EditorSheet.Actions },
                Modifier.testTag("editor_actions"),
            )
        },
        bottomBar = { FormatBar(viewModel, onInsert = { sheet = EditorSheet.Insert }) },
    ) { padding ->
        if (!viewModel.isLoaded) {
            Box(Modifier.fillMaxSize().padding(padding), contentAlignment = Alignment.Center) { CircularProgressIndicator() }
            return@AppScreen
        }
        Column(
            Modifier.fillMaxSize().padding(padding).verticalScroll(rememberScrollState())
                .padding(horizontal = Dimens.screenPadding, vertical = Dimens.gap),
            verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
        ) {
            TitleField(viewModel.title, viewModel::onTitleChange)
            MetadataRow(details, onFolder = { sheet = EditorSheet.Folder }, onTag = { sheet = EditorSheet.Tags })
            SuggestionList(viewModel.suggestions, viewModel::accept, viewModel::dismiss, onCalendar = viewModel::addToCalendar)
            RichBodyField(
                value = viewModel.field,
                richText = viewModel.richText,
                onValueChange = viewModel::onFieldChange,
                onToggleCheckbox = viewModel::toggleCheckbox,
                placeholder = stringResource(R.string.body_hint),
                modifier = Modifier.fillMaxWidth().defaultMinSize(minHeight = 200.dp).testTag("body"),
            )
            details.note?.let { note ->
                AttachmentList(
                    note.attachments, playback,
                    onOpen = { viewModel.openAttachment(it) },
                    onPlay = viewModel::togglePlayback,
                    onSeek = viewModel::seek,
                    onTranscript = { onTranscript(it.id) },
                    onDelete = { viewModel.deleteAttachment(it.id) },
                )
            }
            ReminderChips(details, onDelete = { viewModel.deleteReminder(it) })
            LinkChips(viewModel, details, onOpenNote)
        }
    }

    EditorSheets(sheet, details, viewModel, onChange = { sheet = it }, onRecord, onDraw, onCommand, onSettings)
}

@Composable
private fun TitleField(value: String, onChange: (String) -> Unit) {
    val colors = LocalAppColors.current
    val style = MaterialTheme.typography.headlineMedium.copy(color = colors.ink)
    BasicTextField(
        value = value,
        onValueChange = onChange,
        modifier = Modifier.fillMaxWidth().testTag("title"),
        textStyle = style,
        cursorBrush = SolidColor(colors.blue.face),
        keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences),
        decorationBox = { field ->
            Box {
                if (value.isEmpty()) Text(stringResource(R.string.title_hint), style = style, color = colors.inkSoft)
                field()
            }
        },
    )
}

@Composable
private fun MetadataRow(details: EditorDetails, onFolder: () -> Unit, onTag: () -> Unit) {
    val note = details.note ?: return
    val colors = LocalAppColors.current
    Column(verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
        Text(formatDateTime(note.updatedAt), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
        note.location?.let {
            Text(
                stringResource(R.string.location_stamp, String.format(Locale.ROOT, "%.5f, %.5f", it.latitude, it.longitude)),
                style = MaterialTheme.typography.bodySmall, color = colors.inkSoft,
            )
        }
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            val folder = details.folders.firstOrNull { it.id == note.folderId }
            ChunkyChip(folder?.name ?: stringResource(R.string.no_folder), folder != null, onFolder, icon = Icons.Rounded.Folder)
            note.tags.forEach { tag ->
                val tone = if (tag.color == NoteColor.NONE) colors.blue else colors.tone(tag.color)
                ChunkyChip("#${tag.name}", isSelected = true, onClick = onTag, selectedTone = tone)
            }
            ChunkyChip(stringResource(R.string.add_tag), isSelected = false, onClick = onTag, icon = Icons.Rounded.Add)
        }
    }
}

@Composable
private fun ReminderChips(details: EditorDetails, onDelete: (Long) -> Unit) {
    if (details.reminders.isEmpty()) return
    val colors = LocalAppColors.current
    Column(verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
        Text(stringResource(R.string.reminders), style = MaterialTheme.typography.titleSmall)
        details.reminders.forEach { reminder ->
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                Icon(Icons.Rounded.Alarm, contentDescription = null, tint = colors.inkSoft)
                Column(Modifier.weight(1f)) {
                    Text(reminder.title, style = MaterialTheme.typography.titleSmall)
                    Text(formatDateTime(reminder.at), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
                }
                ChunkyIconButton(Icons.Rounded.Close, stringResource(R.string.delete_reminder), { onDelete(reminder.id) })
            }
        }
    }
}

@Composable
private fun LinkChips(viewModel: EditorViewModel, details: EditorDetails, onOpenNote: (Long) -> Unit) {
    val links = remember(viewModel.richText.text) { NoteLinks.find(viewModel.richText.text).distinctBy { it.title } }
    if (links.isNotEmpty()) {
        ChipSection(stringResource(R.string.linked_notes), links.map { link -> link.title to { viewModel.openLink(link.title); Unit } })
    }
    if (details.backlinks.isNotEmpty()) {
        ChipSection(stringResource(R.string.backlinks), details.backlinks.map { it.displayTitle() to { onOpenNote(it.id) } })
    }
}

@Composable
private fun ChipSection(title: String, chips: List<Pair<String, () -> Unit>>) {
    Column(verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
        Text(title, style = MaterialTheme.typography.titleSmall)
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            chips.forEach { (label, action) -> ChunkyChip(label, isSelected = false, onClick = action, icon = Icons.Rounded.Link) }
        }
    }
}

@Composable
private fun FormatBar(viewModel: EditorViewModel, onInsert: () -> Unit) {
    val colors = LocalAppColors.current
    val active = viewModel.activeStyles()

    @Composable
    fun Tool(icon: ImageVector, label: Int, isActive: Boolean = false, onClick: () -> Unit) =
        ChunkyIconButton(icon, stringResource(label), onClick, tone = if (isActive) colors.blue else colors.neutral)

    Row(
        Modifier.fillMaxWidth().background(colors.canvas).safeBottomPadding().horizontalScroll(rememberScrollState())
            .padding(horizontal = Dimens.screenPadding, vertical = Dimens.gap),
        horizontalArrangement = Arrangement.spacedBy(Dimens.gap),
    ) {
        ChunkyIconButton(Icons.Rounded.Add, stringResource(R.string.insert), onInsert, Modifier.testTag("insert"), tone = colors.green)
        Tool(Icons.Rounded.FormatBold, R.string.bold, RichStyle.BOLD in active) { viewModel.toggleInline(RichStyle.BOLD) }
        Tool(Icons.Rounded.FormatItalic, R.string.italic, RichStyle.ITALIC in active) { viewModel.toggleInline(RichStyle.ITALIC) }
        Tool(Icons.Rounded.Title, R.string.heading) { viewModel.toggleHeading() }
        Tool(Icons.AutoMirrored.Rounded.FormatListBulleted, R.string.bullet_list) { viewModel.toggleLinePrefix(RichText.BULLET) }
        Tool(Icons.Rounded.Checklist, R.string.checklist) { viewModel.toggleLinePrefix(RichText.UNCHECKED) }
    }
}

@Composable
private fun EditorEvents(viewModel: EditorViewModel, snackbar: SnackbarHostState, onBack: () -> Unit, onOpenNote: (Long) -> Unit) {
    val context = LocalContext.current
    val resources = LocalResources.current
    LaunchedEffect(viewModel) {
        viewModel.events.collect { event ->
            when (event) {
                EditorEvent.Close -> onBack()
                is EditorEvent.OpenNote -> onOpenNote(event.id)
                is EditorEvent.Launch -> try {
                    context.startActivity(event.intent)
                } catch (_: ActivityNotFoundException) {
                    snackbar.showSnackbar(resources.getString(R.string.no_app_to_open))
                }
                is EditorEvent.ReminderCreated -> {
                    val message = resources.getString(R.string.reminder_created, formatDateTime(event.reminder.at))
                    val result = snackbar.showSnackbar(message, resources.getString(R.string.undo))
                    if (result == SnackbarResult.ActionPerformed) viewModel.deleteReminder(event.reminder.id)
                }
                is EditorEvent.Message -> snackbar.showSnackbar(resources.getString(event.kind.messageRes))
            }
        }
    }
}

private val EditorEvent.Kind.messageRes: Int
    get() = when (this) {
        EditorEvent.Kind.ATTACH_FAILED -> R.string.attach_failed
        EditorEvent.Kind.LOCATION_FAILED -> R.string.location_failed
        EditorEvent.Kind.CALENDAR_ADDED -> R.string.calendar_added
        EditorEvent.Kind.CALENDAR_MISSING -> R.string.calendar_missing
        EditorEvent.Kind.EXPORTED -> R.string.exported
        EditorEvent.Kind.EXPORT_FAILED -> R.string.export_failed
        EditorEvent.Kind.TOO_SHORT_TO_SUMMARIZE -> R.string.too_short_to_summarize
    }
