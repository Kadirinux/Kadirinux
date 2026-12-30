package com.kadirinux.notdefteri.ui.trash

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Delete
import androidx.compose.material.icons.rounded.DeleteForever
import androidx.compose.material.icons.rounded.RestoreFromTrash
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.kadirinux.notdefteri.NotDefteriApp
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.domain.usecase.displayTitle
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.ConfirmDialog
import com.kadirinux.notdefteri.ui.components.EmptyState
import com.kadirinux.notdefteri.ui.components.formatShortDate
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import javax.inject.Inject

@HiltViewModel
class TrashViewModel @Inject constructor(private val repository: NoteRepository) : ViewModel() {
    val notes = repository.observeTrash().stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), null)

    fun restore(id: Long) = viewModelScope.launch { repository.restore(id) }
    fun delete(ids: List<Long>) = viewModelScope.launch { ids.forEach { repository.deleteForever(it) } }
}

@Composable
fun TrashScreen(onBack: () -> Unit, viewModel: TrashViewModel = hiltViewModel()) {
    val colors = LocalAppColors.current
    val notes by viewModel.notes.collectAsStateWithLifecycle()
    var pendingDelete by remember { mutableStateOf<List<Note>>(emptyList()) }

    AppScreen(
        stringResource(R.string.trash), onBack = onBack,
        actions = {
            ChunkyIconButton(
                Icons.Rounded.DeleteForever, stringResource(R.string.empty_trash), { pendingDelete = notes.orEmpty() },
                tone = colors.red, enabled = !notes.isNullOrEmpty(),
            )
        },
    ) { padding ->
        val list = notes ?: return@AppScreen
        if (list.isEmpty()) {
            EmptyState(Icons.Rounded.Delete, stringResource(R.string.trash_empty), retentionText(), colors.neutral, Modifier.padding(padding))
            return@AppScreen
        }
        LazyColumn(
            Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(Dimens.screenPadding),
            verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
        ) {
            item(key = "info") { Text(retentionText(), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft) }
            items(list, key = { it.id }) { note ->
                TrashedNote(note, Modifier.animateItem(), onRestore = { viewModel.restore(note.id) }, onDelete = { pendingDelete = listOf(note) })
            }
        }
    }

    if (pendingDelete.isNotEmpty()) {
        ConfirmDialog(
            stringResource(R.string.delete_forever), stringResource(R.string.delete_forever_message, pendingDelete.size),
            stringResource(R.string.delete), onConfirm = { viewModel.delete(pendingDelete.map { it.id }); pendingDelete = emptyList() },
            onDismiss = { pendingDelete = emptyList() },
        )
    }
}

@Composable
private fun retentionText(): String = stringResource(R.string.trash_retention, NotDefteriApp.TRASH_RETENTION_DAYS)

@Composable
private fun TrashedNote(note: Note, modifier: Modifier, onRestore: () -> Unit, onDelete: () -> Unit) {
    val colors = LocalAppColors.current
    ChunkySurface(modifier.fillMaxWidth()) {
        Row(
            Modifier.padding(14.dp), horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge), verticalAlignment = Alignment.CenterVertically,
        ) {
            Column(Modifier.weight(1f)) {
                Text(
                    note.displayTitle().ifEmpty { stringResource(R.string.untitled) },
                    style = MaterialTheme.typography.titleMedium, maxLines = 2, overflow = TextOverflow.Ellipsis,
                )
                Text(formatShortDate(note.trashedAt ?: note.updatedAt), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
            }
            ChunkyIconButton(Icons.Rounded.RestoreFromTrash, stringResource(R.string.restore), onRestore, tone = colors.green)
            ChunkyIconButton(Icons.Rounded.DeleteForever, stringResource(R.string.delete_forever), onDelete, tone = colors.red)
        }
    }
}
