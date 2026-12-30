package com.kadirinux.notdefteri.ui.recorder

import android.util.Log
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.NoteAdd
import androidx.compose.material.icons.rounded.Edit
import androidx.compose.material.icons.rounded.PlayArrow
import androidx.compose.material.icons.rounded.Refresh
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalResources
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import androidx.navigation.toRoute
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.audio.SpeakerDiarizer
import com.kadirinux.notdefteri.core.audio.Transcript
import com.kadirinux.notdefteri.core.audio.TranscriptSegment
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.core.text.RichTextEditing
import com.kadirinux.notdefteri.data.settings.SpeechLanguage
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.speech.AudioPlayer
import com.kadirinux.notdefteri.speech.SpeechModels
import com.kadirinux.notdefteri.speech.Transcriber
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyChip
import com.kadirinux.notdefteri.ui.components.ChunkyDialog
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkyProgressBar
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.ChunkyTextField
import com.kadirinux.notdefteri.ui.components.formatDuration
import com.kadirinux.notdefteri.ui.components.rememberText
import com.kadirinux.notdefteri.ui.components.safeBottomPadding
import com.kadirinux.notdefteri.ui.navigation.TranscriptRoute
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.Tone
import com.kadirinux.notdefteri.ui.theme.tabular
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.receiveAsFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import java.io.IOException
import javax.inject.Inject

@HiltViewModel
class TranscriptViewModel @Inject constructor(
    savedState: SavedStateHandle,
    private val attachments: AttachmentRepository,
    private val notes: NoteRepository,
    private val transcriber: Transcriber,
    private val models: SpeechModels,
    private val player: AudioPlayer,
) : ViewModel() {
    private val attachmentId = savedState.toRoute<TranscriptRoute>().attachmentId
    val attachment = attachments.observe(attachmentId).stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), null)

    /** Yeniden işleme sürerken 0..1, aksi halde null. */
    var progress by mutableStateOf<Float?>(null)
        private set
    var language by mutableStateOf(SpeechModels.defaultLanguage())
        private set

    enum class Message { ADDED_TO_NOTE, FAILED }
    private val messageChannel = Channel<Message>(Channel.BUFFERED)
    val messages = messageChannel.receiveAsFlow()

    init {
        viewModelScope.launch { language = models.preferredLanguage() }
    }

    fun selectLanguage(value: SpeechLanguage) { language = value }

    fun reprocess(speakerCount: Int?) {
        val current = attachment.value ?: return
        if (progress != null) return
        progress = 0f
        viewModelScope.launch {
            try {
                val transcript = transcriber.transcribe(current, language, speakerCount) { progress = it }
                attachments.setTranscript(attachmentId, transcript)
            } catch (error: IOException) {
                Log.w("TranscriptViewModel", "Yazıya dökme başarısız", error)
                messageChannel.send(Message.FAILED)
            } finally {
                progress = null
            }
        }
    }

    fun selectTarget(speaker: Int?) = update { it.copy(targetSpeaker = speaker) }

    fun renameSpeaker(speaker: Int, name: String) = update {
        it.copy(speakerNames = if (name.isBlank()) it.speakerNames - speaker else it.speakerNames + (speaker to name.trim()))
    }

    private fun update(change: (Transcript) -> Transcript) {
        val transcript = attachment.value?.transcript ?: return
        viewModelScope.launch { attachments.setTranscript(attachmentId, change(transcript)) }
    }

    fun play(segment: TranscriptSegment) {
        attachment.value?.let { player.play(it, viewModelScope, segment.startMs, segment.endMs) }
    }

    /** Görünen (hedef seçiliyse yalnızca onun) sözleri notun sonuna ekler. */
    fun addToNote(text: String) = viewModelScope.launch {
        val note = attachment.value?.let { notes.get(it.noteId) } ?: return@launch
        notes.updateContent(note.id, note.title, RichTextEditing.append(note.body, RichText(text)))
        messageChannel.send(Message.ADDED_TO_NOTE)
    }

    override fun onCleared() = player.release()
}

private val SPEAKER_COLORS = listOf(NoteColor.BLUE, NoteColor.GREEN, NoteColor.ORANGE, NoteColor.PURPLE, NoteColor.GOLD, NoteColor.RED)

@Composable
private fun speakerTone(speaker: Int): Tone = LocalAppColors.current.tone(SPEAKER_COLORS[speaker % SPEAKER_COLORS.size])

@Composable
private fun speakerName(transcript: Transcript, speaker: Int): String =
    transcript.speakerNames[speaker] ?: stringResource(R.string.speaker_name, speaker + 1)

@Composable
fun TranscriptScreen(onBack: () -> Unit, viewModel: TranscriptViewModel = hiltViewModel()) {
    val attachment by viewModel.attachment.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    val resources = LocalResources.current
    var renamed by remember { mutableStateOf<Int?>(null) }
    var isReprocessOpen by remember { mutableStateOf(false) }
    val transcript = attachment?.transcript

    LaunchedEffect(viewModel) {
        viewModel.messages.collect {
            val message = if (it == TranscriptViewModel.Message.ADDED_TO_NOTE) R.string.added_to_note else R.string.transcription_failed
            snackbar.showSnackbar(resources.getString(message))
        }
    }

    AppScreen(
        title = stringResource(R.string.transcript),
        onBack = onBack,
        snackbar = snackbar,
        actions = {
            ChunkyIconButton(
                Icons.Rounded.Refresh, stringResource(R.string.reprocess), { isReprocessOpen = true }, enabled = viewModel.progress == null,
            )
        },
        bottomBar = {
            if (transcript != null && transcript.visibleSegments().isNotEmpty()) {
                val text = if (transcript.targetSpeaker != null || transcript.speakers.size < 2) transcript.plainText()
                else transcript.segments.map { "${speakerName(transcript, it.speaker)}: ${it.text}" }.joinToString("\n")
                ChunkyButton(
                    stringResource(R.string.add_to_note), { viewModel.addToNote(text) },
                    Modifier.fillMaxWidth().safeBottomPadding().padding(Dimens.screenPadding), icon = Icons.AutoMirrored.Rounded.NoteAdd,
                )
            }
        },
    ) { padding ->
        Column(Modifier.fillMaxSize().padding(padding)) {
            viewModel.progress?.let {
                Column(Modifier.padding(Dimens.screenPadding), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                    Text(stringResource(R.string.transcribing), style = MaterialTheme.typography.titleSmall)
                    ChunkyProgressBar(it)
                }
            }
            when {
                attachment == null -> Unit
                transcript == null || transcript.segments.isEmpty() -> Column(
                    Modifier.padding(Dimens.screenPadding), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
                ) {
                    Text(stringResource(R.string.no_speech_found), style = MaterialTheme.typography.bodyMedium)
                    ChunkyButton(stringResource(R.string.reprocess), { isReprocessOpen = true }, enabled = viewModel.progress == null)
                }
                else -> TranscriptContent(transcript, viewModel, onRename = { renamed = it })
            }
        }
    }

    renamed?.let { speaker ->
        val name = rememberText(transcript?.speakerNames?.get(speaker).orEmpty())
        ChunkyDialog(
            stringResource(R.string.rename_speaker), { renamed = null }, stringResource(R.string.save),
            { viewModel.renameSpeaker(speaker, name.value); renamed = null },
        ) { ChunkyTextField(name.value, { name.value = it.take(30) }, stringResource(R.string.speaker_name, speaker + 1)) }
    }
    if (isReprocessOpen) ReprocessDialog(viewModel, onDismiss = { isReprocessOpen = false })
}

@Composable
private fun TranscriptContent(transcript: Transcript, viewModel: TranscriptViewModel, onRename: (Int) -> Unit) {
    val colors = LocalAppColors.current
    LazyColumn(
        contentPadding = PaddingValues(horizontal = Dimens.screenPadding, vertical = Dimens.gap),
        verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
    ) {
        item(key = "speakers") {
            Column(verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                Text(stringResource(R.string.choose_target), style = MaterialTheme.typography.titleSmall)
                Text(stringResource(R.string.choose_target_hint), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
                FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
                    ChunkyChip(stringResource(R.string.everyone), transcript.targetSpeaker == null, { viewModel.selectTarget(null) })
                    transcript.speakers.forEach { speaker ->
                        ChunkyChip(
                            "${speakerName(transcript, speaker)} · ${formatDuration(transcript.talkTimeMs(speaker))}",
                            isSelected = transcript.targetSpeaker == speaker,
                            onClick = { viewModel.selectTarget(speaker) },
                            selectedTone = speakerTone(speaker),
                        )
                    }
                }
            }
        }
        itemsIndexed(transcript.visibleSegments(), key = { _, segment -> segment.startMs }) { _, segment ->
            val tone = speakerTone(segment.speaker)
            ChunkySurface(Modifier.fillMaxWidth(), tone = tone.copy(face = tone.tint, onFace = colors.ink), border = tone.face) {
                Row(Modifier.padding(12.dp), horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
                    ChunkyIconButton(Icons.Rounded.PlayArrow, stringResource(R.string.play), { viewModel.play(segment) }, tone = tone)
                    Column(Modifier.weight(1f)) {
                        Text(speakerName(transcript, segment.speaker), style = MaterialTheme.typography.titleSmall)
                        Text(formatDuration(segment.startMs), style = MaterialTheme.typography.labelSmall.tabular, color = colors.inkSoft)
                        Text(segment.text, style = MaterialTheme.typography.bodyMedium)
                    }
                    ChunkyIconButton(Icons.Rounded.Edit, stringResource(R.string.rename_speaker), { onRename(segment.speaker) })
                }
            }
        }
    }
}

@Composable
private fun ReprocessDialog(viewModel: TranscriptViewModel, onDismiss: () -> Unit) {
    var speakerCount by remember { mutableStateOf<Int?>(null) }
    ChunkyDialog(
        stringResource(R.string.reprocess), onDismiss, stringResource(R.string.start), { viewModel.reprocess(speakerCount); onDismiss() },
    ) {
        Text(stringResource(R.string.reprocess_hint), style = MaterialTheme.typography.bodySmall)
        Text(stringResource(R.string.speech_language), style = MaterialTheme.typography.titleSmall)
        LanguageChips(viewModel.language, viewModel::selectLanguage)
        Text(stringResource(R.string.speaker_count), style = MaterialTheme.typography.titleSmall)
        FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) {
            ChunkyChip(stringResource(R.string.automatic), speakerCount == null, { speakerCount = null })
            for (count in 1..SpeakerDiarizer.MAX_SPEAKERS) ChunkyChip("$count", speakerCount == count, { speakerCount = count })
        }
    }
}

@Composable
fun LanguageChips(selected: SpeechLanguage, onSelect: (SpeechLanguage) -> Unit) {
    Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gap)) {
        ChunkyChip("Türkçe", selected == SpeechLanguage.TURKISH, { onSelect(SpeechLanguage.TURKISH) })
        ChunkyChip("English", selected == SpeechLanguage.ENGLISH, { onSelect(SpeechLanguage.ENGLISH) })
    }
}
