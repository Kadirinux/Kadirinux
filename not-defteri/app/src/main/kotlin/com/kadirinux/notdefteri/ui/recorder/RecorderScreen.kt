package com.kadirinux.notdefteri.ui.recorder

import android.Manifest
import android.content.Context
import androidx.activity.compose.BackHandler
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Mic
import androidx.compose.material.icons.rounded.Pause
import androidx.compose.material.icons.rounded.PlayArrow
import androidx.compose.material.icons.rounded.RecordVoiceOver
import androidx.compose.material.icons.rounded.Stop
import androidx.compose.material3.CircularProgressIndicator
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
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.toRoute
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.speech.RecordingService
import com.kadirinux.notdefteri.speech.RecordingState
import com.kadirinux.notdefteri.speech.VoiceRecorder
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkyProgressBar
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.EmptyState
import com.kadirinux.notdefteri.ui.components.formatDuration
import com.kadirinux.notdefteri.ui.components.rememberPermissionRequest
import com.kadirinux.notdefteri.ui.components.safeBottomPadding
import com.kadirinux.notdefteri.ui.navigation.RecorderRoute
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.tabular
import dagger.hilt.android.lifecycle.HiltViewModel
import dagger.hilt.android.qualifiers.ApplicationContext
import javax.inject.Inject

@HiltViewModel
class RecorderViewModel @Inject constructor(
    savedState: SavedStateHandle,
    @param:ApplicationContext private val context: Context,
    private val recorder: VoiceRecorder,
) : ViewModel() {
    private val noteId = savedState.toRoute<RecorderRoute>().noteId
    val state = recorder.state

    fun start() {
        recorder.consumeResult()
        RecordingService.start(context, noteId)
    }

    fun togglePause() = recorder.togglePause()
    fun markTarget() = recorder.markTarget()
    fun stop() = recorder.stop()
    fun consumeResult() = recorder.consumeResult()
}

@Composable
fun RecorderScreen(onBack: () -> Unit, onFinished: (attachmentId: Long) -> Unit, viewModel: RecorderViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    var hasStarted by rememberSaveable { mutableStateOf(false) }
    var isDenied by rememberSaveable { mutableStateOf(false) }
    val start = rememberPermissionRequest(Manifest.permission.RECORD_AUDIO) { isGranted ->
        isDenied = !isGranted
        if (isGranted) {
            hasStarted = true
            viewModel.start()
        }
    }

    LaunchedEffect(Unit) { if (!hasStarted && state !is RecordingState.Active) start() }
    LaunchedEffect(state) {
        val finished = state as? RecordingState.Finished
        if (finished != null && hasStarted) {
            viewModel.consumeResult()
            onFinished(finished.attachmentId)
        }
    }
    val active = state as? RecordingState.Active
    // Geri tuşu kaydı sessizce atmasın: önce kaydı bitirir.
    BackHandler(enabled = active != null) { viewModel.stop() }

    AppScreen(
        title = stringResource(R.string.voice_note),
        onBack = { if (active != null) viewModel.stop() else onBack() },
        bottomBar = { if (active != null && !active.isProcessing) RecorderControls(active, viewModel) },
    ) { padding ->
        when {
            active != null -> RecordingContent(active, Modifier.padding(padding))
            isDenied || state is RecordingState.Failed -> EmptyState(
                Icons.Rounded.Mic,
                stringResource(if (isDenied) R.string.microphone_denied else R.string.recording_failed),
                stringResource(R.string.microphone_reason), LocalAppColors.current.red, Modifier.padding(padding),
            ) { ChunkyButton(stringResource(R.string.try_again), start) }
            else -> Unit
        }
    }
}

@Composable
private fun RecordingContent(active: RecordingState.Active, modifier: Modifier) {
    val colors = LocalAppColors.current
    val level by animateFloatAsState(active.level, label = "level")
    Column(
        modifier.fillMaxSize().padding(Dimens.screenPadding),
        verticalArrangement = Arrangement.spacedBy(20.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
    ) {
        Text(formatDuration(active.elapsedMs), style = MaterialTheme.typography.displaySmall.tabular)
        if (active.isProcessing) {
            CircularProgressIndicator()
            Text(stringResource(R.string.separating_speakers), style = MaterialTheme.typography.titleSmall, textAlign = TextAlign.Center)
        } else {
            ChunkyProgressBar(level, tone = if (active.isPaused) colors.gold else colors.red)
            Text(
                stringResource(if (active.isPaused) R.string.recording_paused else R.string.recording_now),
                style = MaterialTheme.typography.titleSmall,
            )
        }
        ChunkySurface(Modifier.fillMaxWidth().weight(1f)) {
            val text = listOf(active.text, active.partial).filter(String::isNotBlank).joinToString(" ")
            // reverseScrolling: yeni gelen sözler hep görünür kalır.
            Text(
                text.ifEmpty { stringResource(R.string.live_text_hint) },
                Modifier.fillMaxSize().verticalScroll(rememberScrollState(), reverseScrolling = true).padding(16.dp),
                style = MaterialTheme.typography.bodyLarge,
                color = if (text.isEmpty()) colors.inkSoft else colors.ink,
            )
        }
    }
}

@Composable
private fun RecorderControls(active: RecordingState.Active, viewModel: RecorderViewModel) {
    val colors = LocalAppColors.current
    val haptics = LocalHapticFeedback.current
    Column(
        Modifier.fillMaxWidth().safeBottomPadding().padding(Dimens.screenPadding),
        verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
    ) {
        Text(stringResource(R.string.mark_target_hint), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
        val markLabel = stringResource(R.string.mark_target)
        ChunkyButton(
            if (active.targetMarks.isEmpty()) markLabel else "$markLabel (${active.targetMarks.size})",
            {
                haptics.performHapticFeedback(HapticFeedbackType.LongPress)
                viewModel.markTarget()
            },
            Modifier.fillMaxWidth(), tone = colors.purple, icon = Icons.Rounded.RecordVoiceOver, enabled = !active.isPaused,
        )
        Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            ChunkyIconButton(
                if (active.isPaused) Icons.Rounded.PlayArrow else Icons.Rounded.Pause,
                stringResource(if (active.isPaused) R.string.resume else R.string.pause), viewModel::togglePause, size = 56.dp, tone = colors.gold,
            )
            ChunkyButton(stringResource(R.string.finish_recording), viewModel::stop, Modifier.weight(1f), tone = colors.red, icon = Icons.Rounded.Stop)
        }
    }
}
