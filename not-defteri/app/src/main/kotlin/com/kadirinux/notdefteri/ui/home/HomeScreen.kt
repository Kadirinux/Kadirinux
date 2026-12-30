package com.kadirinux.notdefteri.ui.home

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.staggeredgrid.LazyVerticalStaggeredGrid
import androidx.compose.foundation.lazy.staggeredgrid.StaggeredGridCells
import androidx.compose.foundation.lazy.staggeredgrid.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Add
import androidx.compose.material.icons.rounded.AutoAwesomeMosaic
import androidx.compose.material.icons.rounded.Close
import androidx.compose.material.icons.rounded.CreateNewFolder
import androidx.compose.material.icons.rounded.Delete
import androidx.compose.material.icons.rounded.EditNote
import androidx.compose.material.icons.rounded.Folder
import androidx.compose.material.icons.rounded.KeyboardVoice
import androidx.compose.material.icons.rounded.Mic
import androidx.compose.material.icons.rounded.MoreVert
import androidx.compose.material.icons.rounded.Search
import androidx.compose.material.icons.rounded.SearchOff
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalBottomSheet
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
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.domain.model.Folder
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.model.Tag
import com.kadirinux.notdefteri.domain.usecase.NoteFilter
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyChip
import com.kadirinux.notdefteri.ui.components.ChunkyDialog
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkyTextField
import com.kadirinux.notdefteri.ui.components.ColorPicker
import com.kadirinux.notdefteri.ui.components.EmptyState
import com.kadirinux.notdefteri.ui.components.rememberText
import com.kadirinux.notdefteri.ui.components.safeBottomPadding
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors

val IMPORT_TYPES = arrayOf("application/pdf", "text/*", "image/*")

private sealed interface HomeDialog {
    data object NewFolder : HomeDialog
    data class EditFolder(val folder: Folder) : HomeDialog
    data class EditTag(val tag: Tag) : HomeDialog
    data class NoteActions(val note: Note) : HomeDialog
}

@Composable
fun HomeScreen(
    onOpenNote: (Long) -> Unit,
    onRecord: (Long) -> Unit,
    onCommand: (listen: Boolean) -> Unit,
    onReminders: () -> Unit,
    onTrash: () -> Unit,
    onSettings: () -> Unit,
    viewModel: HomeViewModel = hiltViewModel(),
) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    var dialog by remember { mutableStateOf<HomeDialog?>(null) }
    var areTemplatesOpen by remember { mutableStateOf(false) }
    val importLauncher = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri -> uri?.let(viewModel::importDocument) }
    val trashedMessage = stringResource(R.string.note_trashed)
    val undoLabel = stringResource(R.string.undo)
    val importFailed = stringResource(R.string.import_failed)

    LaunchedEffect(viewModel) {
        viewModel.events.collect { event ->
            when (event) {
                is HomeEvent.OpenNote -> onOpenNote(event.id)
                is HomeEvent.RecordInto -> onRecord(event.id)
                HomeEvent.ImportFailed -> snackbar.showSnackbar(importFailed)
                is HomeEvent.Trashed ->
                    if (snackbar.showSnackbar(trashedMessage, undoLabel) == SnackbarResult.ActionPerformed) viewModel.undoTrash(event.id)
            }
        }
    }

    AppScreen(
        title = stringResource(R.string.app_name),
        snackbar = snackbar,
        actions = {
            HomeMenu(
                onReminders = onReminders,
                onTrash = onTrash,
                onSettings = onSettings,
                onImport = { importLauncher.launch(IMPORT_TYPES) },
            )
        },
        bottomBar = {
            HomeBottomBar(
                onCommand = { onCommand(false) },
                onListen = { onCommand(true) },
                onTemplates = { areTemplatesOpen = true },
                onRecord = viewModel::recordNote,
                onCreate = viewModel::createNote,
            )
        },
    ) { padding ->
        Column(Modifier.fillMaxSize().padding(padding)) {
            ChunkyTextField(
                value = viewModel.filter.query,
                onValueChange = viewModel::setQuery,
                placeholder = stringResource(R.string.search_hint),
                leadingIcon = Icons.Rounded.Search,
                modifier = Modifier.padding(horizontal = Dimens.screenPadding).testTag("search"),
                trailing = {
                    if (viewModel.filter.query.isNotEmpty()) {
                        IconButton(onClick = { viewModel.setQuery("") }) { Icon(Icons.Rounded.Close, stringResource(R.string.clear)) }
                    }
                },
            )
            FilterRow(
                state = state,
                filter = viewModel.filter,
                onFolder = viewModel::selectFolder,
                onTag = viewModel::selectTag,
                onClear = viewModel::clearFilter,
                onDialog = { dialog = it },
            )
            NoteGrid(state, onOpenNote, onLongPress = { dialog = HomeDialog.NoteActions(it) }, onCreate = viewModel::createNote)
        }
    }

    HomeDialogs(dialog, viewModel, onDismiss = { dialog = null })
    if (areTemplatesOpen) {
        TemplateSheet(onDismiss = { areTemplatesOpen = false }) { template ->
            areTemplatesOpen = false
            viewModel.createFromTemplate(template)
        }
    }
}

@Composable
private fun HomeMenu(onReminders: () -> Unit, onTrash: () -> Unit, onSettings: () -> Unit, onImport: () -> Unit) {
    var isOpen by remember { mutableStateOf(false) }
    Box {
        ChunkyIconButton(Icons.Rounded.MoreVert, stringResource(R.string.menu), { isOpen = true }, Modifier.testTag("menu"))
        DropdownMenu(isOpen, onDismissRequest = { isOpen = false }) {
            val items = listOf(
                R.string.reminders to onReminders,
                R.string.import_document to onImport,
                R.string.trash to onTrash,
                R.string.settings to onSettings,
            )
            for ((label, action) in items) {
                DropdownMenuItem(
                    text = { Text(stringResource(label), style = MaterialTheme.typography.titleSmall) },
                    onClick = { isOpen = false; action() },
                )
            }
        }
    }
}

@Composable
private fun FilterRow(
    state: HomeUiState,
    filter: NoteFilter,
    onFolder: (Long?) -> Unit,
    onTag: (Long?) -> Unit,
    onClear: () -> Unit,
    onDialog: (HomeDialog) -> Unit,
) {
    val colors = LocalAppColors.current
    Row(
        Modifier.fillMaxWidth().horizontalScroll(rememberScrollState()).padding(horizontal = Dimens.screenPadding, vertical = Dimens.gap),
        horizontalArrangement = Arrangement.spacedBy(Dimens.gap),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        ChunkyChip(stringResource(R.string.all_notes), isSelected = filter == NoteFilter(), onClick = onClear)
        state.folders.forEach { folder ->
            ChunkyChip(
                folder.name, isSelected = filter.folderId == folder.id, onClick = { onFolder(folder.id) },
                icon = Icons.Rounded.Folder, onLongClick = { onDialog(HomeDialog.EditFolder(folder)) },
            )
        }
        state.tags.forEach { tag ->
            ChunkyChip(
                "#${tag.name}", isSelected = filter.tagId == tag.id, onClick = { onTag(tag.id) },
                selectedTone = if (tag.color == NoteColor.NONE) colors.blue else colors.tone(tag.color),
                onLongClick = { onDialog(HomeDialog.EditTag(tag)) },
            )
        }
        ChunkyIconButton(Icons.Rounded.CreateNewFolder, stringResource(R.string.new_folder), { onDialog(HomeDialog.NewFolder) })
    }
}

@Composable
private fun NoteGrid(state: HomeUiState, onOpenNote: (Long) -> Unit, onLongPress: (Note) -> Unit, onCreate: () -> Unit) {
    val colors = LocalAppColors.current
    when {
        state.isLoading -> Box(Modifier.fillMaxSize(), contentAlignment = Alignment.Center) { CircularProgressIndicator() }
        state.notes.isEmpty() && state.isFiltered ->
            EmptyState(Icons.Rounded.SearchOff, stringResource(R.string.no_results), stringResource(R.string.no_results_hint), colors.gold)
        state.notes.isEmpty() ->
            EmptyState(Icons.Rounded.EditNote, stringResource(R.string.empty_title), stringResource(R.string.empty_message), colors.green) {
                ChunkyButton(stringResource(R.string.new_note), onCreate, icon = Icons.Rounded.Add)
            }
        else -> LazyVerticalStaggeredGrid(
            columns = StaggeredGridCells.Adaptive(160.dp),
            modifier = Modifier.fillMaxSize().testTag("note_grid"),
            contentPadding = PaddingValues(horizontal = Dimens.screenPadding, vertical = Dimens.gap),
            horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
            verticalItemSpacing = Dimens.gapLarge,
        ) {
            items(state.notes, key = { it.id }) { note ->
                NoteCard(note, onClick = { onOpenNote(note.id) }, onLongClick = { onLongPress(note) }, Modifier.animateItem())
            }
        }
    }
}

@Composable
private fun HomeBottomBar(
    onCommand: () -> Unit,
    onListen: () -> Unit,
    onTemplates: () -> Unit,
    onRecord: () -> Unit,
    onCreate: () -> Unit,
) {
    val colors = LocalAppColors.current
    Column(
        Modifier.fillMaxWidth().background(colors.canvas).safeBottomPadding()
            .padding(horizontal = Dimens.screenPadding, vertical = Dimens.gapLarge),
        verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
    ) {
        Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalAlignment = Alignment.CenterVertically) {
            ChunkyButton(stringResource(R.string.command_hint), onCommand, Modifier.weight(1f).testTag("command"), tone = colors.neutral)
            ChunkyIconButton(Icons.Rounded.KeyboardVoice, stringResource(R.string.voice_command), onListen, tone = colors.blue)
        }
        Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            ChunkyIconButton(Icons.Rounded.AutoAwesomeMosaic, stringResource(R.string.templates), onTemplates, size = 56.dp)
            ChunkyIconButton(Icons.Rounded.Mic, stringResource(R.string.record_voice_note), onRecord, tone = colors.red, size = 56.dp)
            ChunkyButton(
                stringResource(R.string.new_note), onCreate,
                Modifier.weight(1f).testTag("new_note").height(60.dp), icon = Icons.Rounded.Add,
            )
        }
    }
}

@Composable
private fun TemplateSheet(onDismiss: () -> Unit, onSelect: (NoteTemplate) -> Unit) {
    val colors = LocalAppColors.current
    ModalBottomSheet(onDismissRequest = onDismiss, containerColor = colors.canvas) {
        Column(Modifier.padding(Dimens.screenPadding), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            Text(stringResource(R.string.templates), style = MaterialTheme.typography.titleLarge)
            FlowRow(
                horizontalArrangement = Arrangement.spacedBy(Dimens.gap),
                verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
            ) {
                NoteTemplate.entries.forEach { template ->
                    ChunkyButton(stringResource(template.nameRes), { onSelect(template) }, icon = template.icon, tone = colors.tone(template.color))
                }
            }
        }
    }
}

@Composable
private fun HomeDialogs(dialog: HomeDialog?, viewModel: HomeViewModel, onDismiss: () -> Unit) {
    when (dialog) {
        null -> Unit
        HomeDialog.NewFolder -> NameDialog(stringResource(R.string.new_folder), "", onDismiss) { viewModel.createFolder(it) }
        is HomeDialog.EditFolder -> NameDialog(
            stringResource(R.string.edit_folder), dialog.folder.name, onDismiss,
            extra = {
                Text(stringResource(R.string.delete_folder_hint), style = MaterialTheme.typography.bodySmall)
                ChunkyButton(
                    stringResource(R.string.delete_folder), { viewModel.deleteFolder(dialog.folder); onDismiss() },
                    tone = LocalAppColors.current.red, icon = Icons.Rounded.Delete,
                )
            },
        ) { viewModel.renameFolder(dialog.folder, it) }
        is HomeDialog.EditTag -> {
            var color by remember { mutableStateOf(dialog.tag.color) }
            ChunkyDialog("#${dialog.tag.name}", onDismiss, stringResource(R.string.save), { viewModel.setTagColor(dialog.tag, color); onDismiss() }) {
                ColorPicker(color, onSelect = { color = it })
                ChunkyButton(
                    stringResource(R.string.delete_tag), { viewModel.deleteTag(dialog.tag); onDismiss() },
                    tone = LocalAppColors.current.red, icon = Icons.Rounded.Delete,
                )
            }
        }
        is HomeDialog.NoteActions -> {
            var color by remember { mutableStateOf(dialog.note.color) }
            ChunkyDialog(
                stringResource(R.string.note_actions), onDismiss, stringResource(R.string.save),
                { viewModel.setColor(dialog.note, color); onDismiss() },
            ) {
                ColorPicker(color, onSelect = { color = it })
                ChunkyButton(
                    stringResource(if (dialog.note.isPinned) R.string.unpin else R.string.pin),
                    { viewModel.togglePin(dialog.note); onDismiss() }, Modifier.fillMaxWidth(), tone = LocalAppColors.current.gold,
                )
                ChunkyButton(
                    stringResource(R.string.move_to_trash), { viewModel.trash(dialog.note); onDismiss() },
                    Modifier.fillMaxWidth(), tone = LocalAppColors.current.red, icon = Icons.Rounded.Delete,
                )
            }
        }
    }
}

@Composable
private fun NameDialog(title: String, initial: String, onDismiss: () -> Unit, extra: @Composable () -> Unit = {}, onSave: (String) -> Unit) {
    val name = rememberText(initial)
    ChunkyDialog(
        title, onDismiss, stringResource(R.string.save), { onSave(name.value); onDismiss() },
        isConfirmEnabled = name.value.isNotBlank(),
    ) {
        ChunkyTextField(name.value, { name.value = it.take(40) }, stringResource(R.string.folder_name))
        extra()
    }
}
