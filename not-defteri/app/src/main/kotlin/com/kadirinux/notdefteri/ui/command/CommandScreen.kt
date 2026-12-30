package com.kadirinux.notdefteri.ui.command

import android.Manifest
import android.util.Log
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.Send
import androidx.compose.material.icons.automirrored.rounded.Undo
import androidx.compose.material.icons.rounded.KeyboardVoice
import androidx.compose.material.icons.rounded.Stop
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.navigation.toRoute
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.nlu.NoteCommand
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.usecase.CommandPlan
import com.kadirinux.notdefteri.domain.usecase.CommandRunner
import com.kadirinux.notdefteri.domain.usecase.ExecutedCommand
import com.kadirinux.notdefteri.domain.usecase.displayTitle
import com.kadirinux.notdefteri.speech.Transcriber
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyChip
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.ChunkyTextField
import com.kadirinux.notdefteri.ui.components.formatDateTime
import com.kadirinux.notdefteri.ui.components.rememberPermissionRequest
import com.kadirinux.notdefteri.ui.components.rememberText
import com.kadirinux.notdefteri.ui.components.safeBottomPadding
import com.kadirinux.notdefteri.ui.editor.toMillis
import com.kadirinux.notdefteri.ui.navigation.CommandRoute
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.catch
import kotlinx.coroutines.flow.onCompletion
import kotlinx.coroutines.launch
import javax.inject.Inject

@HiltViewModel
class CommandViewModel @Inject constructor(
    savedState: SavedStateHandle,
    private val runner: CommandRunner,
    private val transcriber: Transcriber,
) : ViewModel() {
    private val route = savedState.toRoute<CommandRoute>()
    val startsListening = route.listen
    private val currentNoteId = route.noteId.takeIf { it > 0 }

    var plan by mutableStateOf<CommandPlan?>(null)
        private set
    var executed by mutableStateOf<ExecutedCommand?>(null)
        private set
    var isUndone by mutableStateOf(false)
        private set
    var isListening by mutableStateOf(false)
        private set
    var hasListeningFailed by mutableStateOf(false)
        private set
    private var listeningJob: Job? = null

    fun submit(text: String) = viewModelScope.launch {
        executed = null
        isUndone = false
        val next = runner.plan(text, currentNoteId)
        plan = next
        if (next is CommandPlan.Ready && !next.needsConfirmation) execute(next.command, null)
    }

    fun execute(command: NoteCommand, note: Note?) = viewModelScope.launch {
        plan = null
        executed = runner.execute(command, note)
    }

    fun cancel() { plan = null }

    fun undo() = viewModelScope.launch {
        if (isUndone) return@launch
        isUndone = true
        executed?.undo?.invoke()
    }

    fun listen(onText: (String) -> Unit) {
        if (isListening) return stopListening()
        isListening = true
        hasListeningFailed = false
        listeningJob = viewModelScope.launch {
            transcriber.dictate()
                .catch { error ->
                    Log.w("CommandViewModel", "Sesli komut alınamadı", error)
                    hasListeningFailed = true
                }
                .onCompletion { isListening = false }
                .collect { dictation ->
                    when (dictation) {
                        is Transcriber.Dictation.Partial -> if (dictation.text.isNotBlank()) onText(dictation.text)
                        is Transcriber.Dictation.Final -> {
                            onText(dictation.text)
                            if (dictation.text.isNotBlank()) submit(dictation.text)
                        }
                    }
                }
        }
    }

    fun stopListening() { listeningJob?.cancel() }
}

@Composable
fun CommandScreen(onBack: () -> Unit, onOpenNote: (Long) -> Unit, onSearch: (String) -> Unit, viewModel: CommandViewModel = hiltViewModel()) {
    val colors = LocalAppColors.current
    val input = rememberText()
    var hasAutoStarted by rememberSaveable { mutableStateOf(false) }
    val listen = rememberPermissionRequest(Manifest.permission.RECORD_AUDIO) { isGranted ->
        if (isGranted) viewModel.listen { input.value = it }
    }
    LaunchedEffect(Unit) {
        if (viewModel.startsListening && !hasAutoStarted) {
            hasAutoStarted = true
            listen()
        }
    }
    LaunchedEffect(viewModel.plan) { (viewModel.plan as? CommandPlan.Search)?.let { viewModel.cancel(); onSearch(it.query) } }

    AppScreen(
        title = stringResource(R.string.command),
        onBack = onBack,
        bottomBar = {
            Row(
                Modifier.fillMaxWidth().safeBottomPadding().padding(Dimens.screenPadding),
                horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalAlignment = Alignment.CenterVertically,
            ) {
                ChunkyTextField(
                    input.value, { input.value = it }, stringResource(if (viewModel.isListening) R.string.listening else R.string.command_hint),
                    Modifier.weight(1f).testTag("command_input"),
                    keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences, imeAction = ImeAction.Send),
                    keyboardActions = KeyboardActions(onSend = { viewModel.submit(input.value) }),
                )
                ChunkyIconButton(
                    if (viewModel.isListening) Icons.Rounded.Stop else Icons.Rounded.KeyboardVoice,
                    stringResource(if (viewModel.isListening) R.string.stop_listening else R.string.voice_command), listen,
                    tone = if (viewModel.isListening) colors.red else colors.blue,
                )
                ChunkyIconButton(
                    Icons.AutoMirrored.Rounded.Send, stringResource(R.string.run_command), { viewModel.submit(input.value) },
                    Modifier.testTag("run_command"), tone = colors.green, enabled = input.value.isNotBlank() && !viewModel.isListening,
                )
            }
        },
    ) { padding ->
        Column(
            Modifier.fillMaxSize().padding(padding).verticalScroll(rememberScrollState()).padding(Dimens.screenPadding),
            verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
        ) {
            if (viewModel.hasListeningFailed) Notice(stringResource(R.string.listening_failed))
            when (val plan = viewModel.plan) {
                CommandPlan.NotUnderstood -> Notice(stringResource(R.string.command_not_understood))
                is CommandPlan.NoteNotFound -> Notice(
                    if (plan.query.isEmpty()) stringResource(R.string.command_no_note) else stringResource(R.string.command_note_not_found, plan.query),
                )
                is CommandPlan.NoteIsLocked -> Notice(stringResource(R.string.command_note_locked, plan.note.displayTitle()))
                is CommandPlan.Ready -> if (plan.needsConfirmation) Confirmation(plan, viewModel)
                is CommandPlan.Search, null -> Unit
            }
            viewModel.executed?.let { Result(it, viewModel, onOpenNote) }
            Examples(onSelect = { input.value = it })
        }
    }
}

@Composable
private fun Notice(text: String) {
    val colors = LocalAppColors.current
    ChunkySurface(Modifier.fillMaxWidth(), tone = colors.orange.copy(face = colors.orange.tint), border = colors.orange.face) {
        Text(text, Modifier.padding(16.dp), style = MaterialTheme.typography.titleSmall, color = colors.ink)
    }
}

@Composable
private fun Confirmation(plan: CommandPlan.Ready, viewModel: CommandViewModel) {
    val colors = LocalAppColors.current
    val untitled = stringResource(R.string.untitled)
    val isDestructive = plan.command is NoteCommand.Delete
    ChunkySurface(Modifier.fillMaxWidth().testTag("confirmation"), tone = colors.blue.copy(face = colors.blue.tint), border = colors.blue.face) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            val single = plan.candidates.singleOrNull()
            Text(
                if (single != null) describe(plan.command, single.displayTitle().ifEmpty { untitled }) else stringResource(R.string.which_note),
                style = MaterialTheme.typography.titleMedium, color = colors.ink,
            )
            if (single == null) {
                plan.candidates.forEach { note ->
                    ChunkyButton(
                        note.displayTitle().ifEmpty { untitled }, { viewModel.execute(plan.command, note) },
                        Modifier.fillMaxWidth(), tone = if (isDestructive) colors.red else colors.neutral,
                    )
                }
            }
            Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                ChunkyButton(stringResource(R.string.cancel), viewModel::cancel, tone = colors.neutral)
                if (single != null) {
                    ChunkyButton(
                        stringResource(R.string.confirm), { viewModel.execute(plan.command, single) },
                        Modifier.testTag("confirm_command"), tone = if (isDestructive) colors.red else colors.green,
                    )
                }
            }
        }
    }
}

/** Onay sorusunun metni. */
@Composable
private fun describe(command: NoteCommand, title: String): String = when (command) {
    is NoteCommand.Delete -> stringResource(R.string.confirm_delete, title)
    is NoteCommand.Move -> stringResource(R.string.confirm_move, title, command.folder)
    is NoteCommand.Append -> stringResource(R.string.confirm_append, title, command.text)
    is NoteCommand.Rename -> stringResource(R.string.confirm_rename, title, command.newTitle)
    is NoteCommand.Tag -> stringResource(R.string.confirm_tag, title, command.tag)
    is NoteCommand.Pin -> stringResource(if (command.pinned) R.string.confirm_pin else R.string.confirm_unpin, title)
    is NoteCommand.Create, is NoteCommand.Remind, is NoteCommand.Search -> title
}

@Composable
private fun Result(executed: ExecutedCommand, viewModel: CommandViewModel, onOpenNote: (Long) -> Unit) {
    val colors = LocalAppColors.current
    val message = when (val command = executed.command) {
        is NoteCommand.Create -> stringResource(R.string.done_created, executed.noteTitle.ifEmpty { stringResource(R.string.untitled) })
        is NoteCommand.Remind -> stringResource(R.string.done_reminder, command.title, formatDateTime(command.at.toMillis()))
        is NoteCommand.Delete -> stringResource(R.string.done_deleted, executed.noteTitle)
        else -> stringResource(R.string.done_changed, executed.noteTitle)
    }
    ChunkySurface(Modifier.fillMaxWidth().testTag("command_result"), tone = colors.green.copy(face = colors.green.tint), border = colors.green.face) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            Text(
                if (viewModel.isUndone) stringResource(R.string.undone) else message,
                style = MaterialTheme.typography.titleMedium, color = colors.ink,
            )
            if (!viewModel.isUndone) {
                Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                    ChunkyButton(stringResource(R.string.undo), { viewModel.undo() }, tone = colors.gold, icon = Icons.AutoMirrored.Rounded.Undo)
                    val noteId = executed.noteId
                    if (noteId != null && executed.command !is NoteCommand.Delete) {
                        ChunkyButton(stringResource(R.string.open_note), { onOpenNote(noteId) }, tone = colors.neutral)
                    }
                }
            }
        }
    }
}

@Composable
private fun Examples(onSelect: (String) -> Unit) {
    val examples = listOf(
        R.string.example_create, R.string.example_append, R.string.example_move,
        R.string.example_tag, R.string.example_remind, R.string.example_search, R.string.example_delete,
    )
    Text(stringResource(R.string.examples), style = MaterialTheme.typography.titleSmall)
    FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
        examples.forEach { example ->
            val text = stringResource(example)
            ChunkyChip(text, isSelected = false, onClick = { onSelect(text) })
        }
    }
}
