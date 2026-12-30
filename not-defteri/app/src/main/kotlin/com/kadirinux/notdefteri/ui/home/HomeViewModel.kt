package com.kadirinux.notdefteri.ui.home

import android.content.Context
import android.net.Uri
import android.util.Log
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.runtime.snapshotFlow
import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.navigation.toRoute
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.domain.model.Folder
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.model.Tag
import com.kadirinux.notdefteri.domain.repository.FolderRepository
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.domain.repository.TagRepository
import com.kadirinux.notdefteri.domain.usecase.NoteFilter
import com.kadirinux.notdefteri.export.DocumentImporter
import com.kadirinux.notdefteri.ui.navigation.HomeRoute
import dagger.hilt.android.lifecycle.HiltViewModel
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.receiveAsFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import java.io.IOException
import java.time.LocalDate
import java.time.format.DateTimeFormatter
import java.time.format.FormatStyle
import javax.inject.Inject

data class HomeUiState(
    val isLoading: Boolean = true,
    val notes: List<Note> = emptyList(),
    val folders: List<Folder> = emptyList(),
    val tags: List<Tag> = emptyList(),
    val isFiltered: Boolean = false,
)

sealed interface HomeEvent {
    data class OpenNote(val id: Long) : HomeEvent
    data class RecordInto(val id: Long) : HomeEvent
    data class Trashed(val id: Long) : HomeEvent
    data object ImportFailed : HomeEvent
}

@HiltViewModel
class HomeViewModel @Inject constructor(
    @param:ApplicationContext private val context: Context,
    savedState: SavedStateHandle,
    private val notes: NoteRepository,
    private val folders: FolderRepository,
    private val tags: TagRepository,
    private val importer: DocumentImporter,
) : ViewModel() {
    var filter by mutableStateOf(NoteFilter(query = savedState.toRoute<HomeRoute>().query))
        private set

    private val eventChannel = Channel<HomeEvent>(Channel.BUFFERED)
    val events = eventChannel.receiveAsFlow()

    val state: StateFlow<HomeUiState> = combine(
        notes.observeActive(), folders.observeAll(), tags.observeAll(), snapshotFlow { filter },
    ) { allNotes, allFolders, allTags, current ->
        HomeUiState(false, current.apply(allNotes), allFolders, allTags, isFiltered = current != NoteFilter())
    }.flowOn(Dispatchers.Default).stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), HomeUiState())

    fun setQuery(query: String) { filter = filter.copy(query = query) }

    fun selectFolder(id: Long?) { filter = filter.copy(folderId = id.takeIf { it != filter.folderId }) }

    fun selectTag(id: Long?) { filter = filter.copy(tagId = id.takeIf { it != filter.tagId }) }

    fun clearFilter() { filter = NoteFilter() }

    fun createNote() = launchEvent { HomeEvent.OpenNote(notes.create(folderId = filter.folderId)) }

    fun recordNote() = launchEvent { HomeEvent.RecordInto(notes.create(folderId = filter.folderId)) }

    fun createFromTemplate(template: NoteTemplate) = launchEvent {
        val date = LocalDate.now().format(DateTimeFormatter.ofLocalizedDate(FormatStyle.MEDIUM))
        HomeEvent.OpenNote(notes.create(template.title(context, date), template.body(context), filter.folderId))
    }

    fun importDocument(uri: Uri) = launchEvent {
        try {
            val text = importer.extractText(uri)
            val id = notes.create(text?.title.orEmpty(), text?.body ?: RichText(), filter.folderId)
            importer.attach(id, uri)
            HomeEvent.OpenNote(id)
        } catch (error: IOException) {
            Log.w("HomeViewModel", "Dosya içe aktarılamadı", error)
            HomeEvent.ImportFailed
        }
    }

    fun trash(note: Note) = launchEvent {
        notes.moveToTrash(note.id)
        HomeEvent.Trashed(note.id)
    }

    fun undoTrash(id: Long) { viewModelScope.launch { notes.restore(id) } }

    fun togglePin(note: Note) { viewModelScope.launch { notes.setPinned(note.id, !note.isPinned) } }

    fun setColor(note: Note, color: NoteColor) { viewModelScope.launch { notes.setColor(note.id, color) } }

    fun createFolder(name: String) { viewModelScope.launch { folders.getOrCreate(name) } }

    fun renameFolder(folder: Folder, name: String) { viewModelScope.launch { folders.rename(folder.id, name) } }

    fun deleteFolder(folder: Folder) {
        if (filter.folderId == folder.id) selectFolder(null)
        viewModelScope.launch { folders.delete(folder.id) }
    }

    fun setTagColor(tag: Tag, color: NoteColor) { viewModelScope.launch { tags.setColor(tag.id, color) } }

    fun deleteTag(tag: Tag) {
        if (filter.tagId == tag.id) selectTag(null)
        viewModelScope.launch { tags.delete(tag.id) }
    }

    private fun launchEvent(block: suspend () -> HomeEvent) {
        viewModelScope.launch { eventChannel.send(block()) }
    }
}
