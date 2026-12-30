package com.kadirinux.notdefteri.ui.editor

import android.content.Intent
import android.net.Uri
import android.util.Log
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.ui.text.TextRange
import androidx.compose.ui.text.input.TextFieldValue
import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.navigation.toRoute
import com.kadirinux.notdefteri.core.ai.AutoTagger
import com.kadirinux.notdefteri.core.ai.Summarizer
import com.kadirinux.notdefteri.core.nlu.NoteAnalyzer
import com.kadirinux.notdefteri.core.nlu.NoteSuggestion
import com.kadirinux.notdefteri.core.text.NoteLinks
import com.kadirinux.notdefteri.core.text.RichStyle
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.core.text.RichTextEditing
import com.kadirinux.notdefteri.core.text.UndoHistory
import com.kadirinux.notdefteri.core.text.WebClip
import com.kadirinux.notdefteri.core.text.folded
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.data.files.LocationReader
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.di.ApplicationScope
import com.kadirinux.notdefteri.domain.model.Attachment
import com.kadirinux.notdefteri.domain.model.Folder
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.domain.model.Reminder
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import com.kadirinux.notdefteri.domain.repository.FolderRepository
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.domain.repository.ReminderRepository
import com.kadirinux.notdefteri.domain.repository.TagRepository
import com.kadirinux.notdefteri.domain.usecase.displayTitle
import com.kadirinux.notdefteri.export.DocumentImporter
import com.kadirinux.notdefteri.export.ExportFormat
import com.kadirinux.notdefteri.export.NoteFileExporter
import com.kadirinux.notdefteri.reminder.CalendarWriter
import com.kadirinux.notdefteri.speech.AudioPlayer
import com.kadirinux.notdefteri.ui.navigation.EditorRoute
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.receiveAsFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import java.io.IOException
import java.time.LocalDateTime
import java.time.ZoneId
import java.util.Locale
import javax.inject.Inject

/** Notun metin dışındaki, veritabanından izlenen bilgileri. */
data class EditorDetails(
    val note: Note? = null,
    val folders: List<Folder> = emptyList(),
    val reminders: List<Reminder> = emptyList(),
    /** Bu nota [[bağlantı]] veren notlar. */
    val backlinks: List<Note> = emptyList(),
    val otherNotes: List<Note> = emptyList(),
)

sealed interface EditorEvent {
    data class Message(val kind: Kind) : EditorEvent
    data class ReminderCreated(val reminder: Reminder) : EditorEvent
    data class OpenNote(val id: Long) : EditorEvent
    data class Launch(val intent: Intent) : EditorEvent
    data object Close : EditorEvent

    enum class Kind { ATTACH_FAILED, LOCATION_FAILED, CALENDAR_ADDED, CALENDAR_MISSING, EXPORTED, EXPORT_FAILED, TOO_SHORT_TO_SUMMARIZE }
}

@HiltViewModel
class EditorViewModel @Inject constructor(
    savedState: SavedStateHandle,
    private val notes: NoteRepository,
    private val folders: FolderRepository,
    private val tags: TagRepository,
    private val attachments: AttachmentRepository,
    private val reminders: ReminderRepository,
    private val settings: SettingsRepository,
    private val importer: DocumentImporter,
    private val exporter: NoteFileExporter,
    private val files: AttachmentStore,
    private val location: LocationReader,
    private val calendar: CalendarWriter,
    private val player: AudioPlayer,
    @param:ApplicationScope private val applicationScope: CoroutineScope,
) : ViewModel() {
    val noteId: Long = savedState.toRoute<EditorRoute>().noteId

    var title by mutableStateOf("")
        private set
    var richText by mutableStateOf(RichText())
        private set
    var field by mutableStateOf(TextFieldValue())
        private set
    /** İmleç bir yerde dururken seçilen, yazılacak metne uygulanacak biçimler. */
    var typingStyles by mutableStateOf<Set<RichStyle>?>(null)
        private set
    var isLoaded by mutableStateOf(false)
        private set
    /** Kilitli not, kimlik doğrulanana kadar gizlidir. */
    var isConcealed by mutableStateOf(false)
        private set
    var suggestions by mutableStateOf<List<NoteSuggestion>>(emptyList())
        private set
    var summary by mutableStateOf<List<String>?>(null)
        private set
    var canUndo by mutableStateOf(false)
        private set
    var canRedo by mutableStateOf(false)
        private set

    private data class Snapshot(val title: String, val body: RichText, val selection: TextRange)

    private var history = UndoHistory(Snapshot("", RichText(), TextRange.Zero))
    private var isDirty = false
    private var isClosed = false
    private var saveJob: Job? = null
    private var analysisJob: Job? = null
    private val saveMutex = Mutex()
    private val eventChannel = Channel<EditorEvent>(Channel.BUFFERED)
    val events = eventChannel.receiveAsFlow()
    val playback = player.state
    val isPinConfigured: StateFlow<Boolean> = settings.settings.map { it.isLockEnabled }
        .stateIn(viewModelScope, SharingStarted.Eagerly, false)

    val details: StateFlow<EditorDetails> = combine(
        notes.observe(noteId), folders.observeAll(), reminders.observeForNote(noteId), notes.observeActive(),
    ) { note, allFolders, noteReminders, allNotes ->
        val others = allNotes.filter { it.id != noteId }
        val ownTitle = note?.displayTitle()?.folded().orEmpty()
        // Kilitli notun içeriği bağlantı listesinde de kullanılmaz.
        val backlinks = if (ownTitle.isEmpty()) emptyList()
        else others.filter { !it.isLocked && ownTitle in NoteLinks.titles(it.body.text) }
        EditorDetails(note, allFolders, noteReminders, backlinks, others)
    }.flowOn(Dispatchers.Default).stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), EditorDetails())

    init {
        viewModelScope.launch {
            notes.observe(noteId).collect { note ->
                if (note == null) {
                    if (isLoaded && !isClosed) close()
                    return@collect
                }
                if (!isLoaded) {
                    isConcealed = note.isLocked && settings.current().isLockEnabled
                    show(note)
                    isLoaded = true
                    if (!isConcealed) scheduleAnalysis(0)
                } else if (!isDirty && (note.title != title || note.body != richText)) {
                    // Komut ya da konuşma dökümü ekranı notu değiştirdiyse güncel hali göster.
                    show(note)
                }
            }
        }
    }

    private fun show(note: Note) {
        title = note.title
        richText = note.body
        field = TextFieldValue(note.body.text, TextRange(note.body.text.length))
        history = UndoHistory(Snapshot(note.title, note.body, field.selection))
        updateHistoryState()
    }

    fun reveal() {
        isConcealed = false
        scheduleAnalysis(0)
    }

    // --- Düzenleme ---

    fun onTitleChange(value: String) {
        title = value.replace("\n", " ").take(MAX_TITLE_LENGTH)
        onEdited()
    }

    fun onFieldChange(value: TextFieldValue) {
        if (value.text == field.text) {
            if (value.selection != field.selection) typingStyles = null
            field = value
            return
        }
        val result = RichTextEditing.applyInput(richText, value.text, value.selection.start, value.selection.end, typingStyles)
        richText = result.value
        // Metin klavyenin verdiğiyle aynıysa yazım durumunu (composition) koru; aksi halde öneriler bozulur.
        field = if (result.value.text == value.text) value
        else TextFieldValue(result.value.text, TextRange(result.selectionStart, result.selectionEnd))
        onEdited()
    }

    fun toggleInline(style: RichStyle) {
        val selection = field.selection
        if (selection.collapsed) {
            val current = activeStyles()
            typingStyles = if (style in current) current - style else current + style
        } else {
            replaceBody(RichTextEditing.toggleInline(richText, style, selection.min, selection.max), selection)
        }
    }

    fun toggleHeading() {
        val selection = field.selection
        replaceBody(RichTextEditing.toggleHeading(richText, selection.min, selection.max), selection)
    }

    fun toggleLinePrefix(prefix: String) {
        val result = RichTextEditing.toggleLinePrefix(richText, prefix, field.selection.min, field.selection.max)
        replaceBody(result.value, TextRange(result.selectionStart, result.selectionEnd))
    }

    fun toggleCheckbox(offset: Int) {
        RichTextEditing.toggleCheckboxAt(richText, offset)?.let { replaceBody(it, field.selection) }
    }

    fun activeStyles(): Set<RichStyle> = typingStyles ?: RichStyle.entries
        .filter { it != RichStyle.HEADING && richText.hasStyle(it, field.selection.min, field.selection.max) }.toSet()

    fun insertText(text: String) {
        val selection = field.selection
        val updated = field.text.replaceRange(selection.min, selection.max, text)
        val cursor = selection.min + text.length
        val result = RichTextEditing.applyInput(richText, updated, cursor, typingStyles = emptySet())
        replaceBody(result.value, TextRange(result.selectionStart))
    }

    fun insertWebClip(clip: WebClip) = insertText(listOf(clip.title, clip.summary, clip.url).filter(String::isNotEmpty).joinToString("\n"))

    fun undo() { history.undo()?.let(::restore) }

    fun redo() { history.redo()?.let(::restore) }

    private fun restore(snapshot: Snapshot) {
        title = snapshot.title
        richText = snapshot.body
        field = TextFieldValue(snapshot.body.text, snapshot.selection)
        typingStyles = null
        updateHistoryState()
        scheduleSave()
    }

    private fun replaceBody(value: RichText, selection: TextRange) {
        richText = value
        field = TextFieldValue(value.text, selection)
        onEdited(mergeable = false)
    }

    private fun onEdited(mergeable: Boolean = true) {
        history.record(Snapshot(title, richText, field.selection), System.currentTimeMillis(), mergeable)
        updateHistoryState()
        scheduleSave()
        scheduleAnalysis(ANALYSIS_DELAY_MS)
    }

    private fun updateHistoryState() {
        canUndo = history.canUndo
        canRedo = history.canRedo
    }

    // --- Kaydetme ---

    private fun scheduleSave() {
        isDirty = true
        saveJob?.cancel()
        saveJob = viewModelScope.launch {
            delay(SAVE_DELAY_MS)
            save()
        }
    }

    /** Ekran arka plana geçerken bekleyen değişikliği hemen yazar. */
    fun flush() {
        if (isDirty) applicationScope.launch { save() }
    }

    private suspend fun save() = saveMutex.withLock {
        if (!isDirty || isClosed) return@withLock
        val savedTitle = title
        val savedBody = richText
        notes.updateContent(noteId, savedTitle, savedBody)
        if (savedTitle == title && savedBody == richText) isDirty = false
    }

    override fun onCleared() {
        player.release()
        if (!isLoaded || isClosed) return
        applicationScope.launch {
            save()
            discardIfEmpty()
        }
    }

    /** Hiçbir şey yazılmadan kapatılan not listede boş kart olarak kalmasın. */
    private suspend fun discardIfEmpty() {
        val note = notes.get(noteId) ?: return
        val hasText = note.title.isNotBlank() || note.body.text.lines().any { line ->
            RichText.LINE_PREFIXES.fold(line) { value, prefix -> value.removePrefix(prefix) }.isNotBlank()
        }
        if (!hasText && note.attachments.isEmpty() && reminders.observeForNote(noteId).first().isEmpty()) notes.deleteForever(noteId)
    }

    // --- Öneriler ---

    private fun scheduleAnalysis(delayMs: Long) {
        analysisJob?.cancel()
        analysisJob = viewModelScope.launch {
            delay(delayMs)
            suggestions = if (settings.current().areSuggestionsEnabled) analyze() else emptyList()
        }
    }

    private suspend fun analyze(): List<NoteSuggestion> {
        val currentTitle = title
        val currentBody = richText
        val tagNames = notes.get(noteId)?.tags?.map { it.name }?.toSet().orEmpty()
        val dismissed = settings.dismissedSuggestions.first()
        val reminderTimes = reminders.observeForNote(noteId).first().map { it.at }.toSet()
        return withContext(Dispatchers.Default) {
            val found = NoteAnalyzer.analyze(currentTitle, currentBody, LocalDateTime.now(), tagNames)
            val suggestedTags = AutoTagger.suggest(currentTitle, currentBody.text, Locale.getDefault().language, tagNames, limit = 2)
            (found + suggestedTags.map(NoteSuggestion::Tag))
                .filter { "$noteId:${it.key}" !in dismissed }
                .filterNot { it is NoteSuggestion.Reminder && it.at.toMillis() in reminderTimes }
        }
    }

    fun accept(suggestion: NoteSuggestion) {
        suggestions = suggestions - suggestion
        when (suggestion) {
            is NoteSuggestion.Reminder -> createReminder(suggestion.title, suggestion.at.toMillis())
            is NoteSuggestion.Checklist ->
                replaceBody(RichTextEditing.convertLinesToChecklist(richText, suggestion.lines.toSet()), TextRange.Zero)
            is NoteSuggestion.Person -> addTag(suggestion.name)
            is NoteSuggestion.Tag -> addTag(suggestion.name)
        }
        dismissPermanently(suggestion)
    }

    fun dismiss(suggestion: NoteSuggestion) {
        suggestions = suggestions - suggestion
        dismissPermanently(suggestion)
    }

    private fun dismissPermanently(suggestion: NoteSuggestion) {
        viewModelScope.launch { settings.dismissSuggestion(noteId, suggestion.key) }
    }

    fun addToCalendar(title: String, atMillis: Long) = viewModelScope.launch {
        val isAdded = calendar.addEvent(title, atMillis)
        send(if (isAdded) EditorEvent.Kind.CALENDAR_ADDED else EditorEvent.Kind.CALENDAR_MISSING)
    }

    fun summarize() {
        val sentences = Summarizer.summarize(richText.text)
        if (sentences.isEmpty()) send(EditorEvent.Kind.TOO_SHORT_TO_SUMMARIZE) else summary = sentences
    }

    fun closeSummary() { summary = null }

    /** Özeti başlığıyla birlikte notun başına ekler. */
    fun insertSummary(heading: String) {
        val sentences = summary ?: return
        val block = heading + "\n" + sentences.joinToString("\n") { RichText.BULLET + it } + "\n\n"
        val headed = RichTextEditing.toggleHeading(RichText(block), 0, heading.length)
        val shifted = richText.spans.map { it.copy(start = it.start + block.length, end = it.end + block.length) }
        replaceBody(RichText(block + richText.text, headed.spans + shifted), TextRange(block.length))
        summary = null
    }

    // --- Not bilgileri ---

    fun createReminder(title: String, atMillis: Long) = viewModelScope.launch {
        eventChannel.send(EditorEvent.ReminderCreated(reminders.create(noteId, title, atMillis)))
    }

    fun deleteReminder(id: Long) = viewModelScope.launch { reminders.delete(id) }

    fun addTag(name: String) = viewModelScope.launch { if (name.isNotBlank()) tags.addToNote(noteId, name) }

    fun removeTag(id: Long) = viewModelScope.launch { tags.removeFromNote(noteId, id) }

    fun setColor(color: NoteColor) = viewModelScope.launch { notes.setColor(noteId, color) }

    fun setFolder(id: Long?) = viewModelScope.launch { notes.setFolder(noteId, id) }

    fun moveToNewFolder(name: String) = viewModelScope.launch { notes.setFolder(noteId, folders.getOrCreate(name).id) }

    fun togglePin() = viewModelScope.launch { details.value.note?.let { notes.setPinned(noteId, !it.isPinned) } }

    fun setLocked(isLocked: Boolean) = viewModelScope.launch {
        save()
        notes.setLocked(noteId, isLocked)
    }

    fun stampLocation() = viewModelScope.launch {
        val point = location.current()
        if (point == null) send(EditorEvent.Kind.LOCATION_FAILED) else notes.setLocation(noteId, point)
    }

    fun removeLocation() = viewModelScope.launch { notes.setLocation(noteId, null) }

    fun trash() = viewModelScope.launch {
        save()
        notes.moveToTrash(noteId)
        close()
    }

    private suspend fun close() {
        isClosed = true
        eventChannel.send(EditorEvent.Close)
    }

    /** Bağlantıdaki başlığa sahip notu açar; yoksa o başlıkla oluşturur. */
    fun openLink(linkTitle: String) = viewModelScope.launch {
        val existing = notes.getActive().firstOrNull { it.displayTitle().folded() == linkTitle.folded() }
        eventChannel.send(EditorEvent.OpenNote(existing?.id ?: notes.create(linkTitle)))
    }

    // --- Ekler ---

    fun attach(uris: List<Uri>) = viewModelScope.launch {
        for (uri in uris) {
            try {
                importer.attach(noteId, uri)
            } catch (error: IOException) {
                Log.w(TAG, "Ek alınamadı", error)
                send(EditorEvent.Kind.ATTACH_FAILED)
            } catch (error: SecurityException) {
                Log.w(TAG, "Eke erişim yok", error)
                send(EditorEvent.Kind.ATTACH_FAILED)
            }
        }
    }

    fun newCameraFile() = files.newCameraFile()

    fun cameraUri(file: java.io.File): Uri = files.uriFor(file)

    fun attachCameraPhoto(file: java.io.File) = viewModelScope.launch {
        try {
            importer.attach(noteId, files.uriFor(file))
        } catch (error: IOException) {
            Log.w(TAG, "Fotoğraf alınamadı", error)
            send(EditorEvent.Kind.ATTACH_FAILED)
        } finally {
            file.delete() // Çözülmüş kopya diskte kalmasın.
        }
    }

    fun deleteAttachment(id: Long) = viewModelScope.launch {
        if (player.state.value.attachmentId == id) player.release()
        attachments.delete(id)
    }

    fun openAttachment(attachment: Attachment) = viewModelScope.launch {
        val uri = withContext(Dispatchers.IO) { files.decryptForSharing(attachment) }
        val intent = Intent(Intent.ACTION_VIEW).setDataAndType(uri, attachment.mimeType)
            .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
        eventChannel.send(EditorEvent.Launch(intent))
    }

    fun togglePlayback(attachment: Attachment) = player.toggle(attachment, viewModelScope)

    fun seek(positionMs: Long) = player.seekTo(positionMs)

    // --- Paylaşma ve dışa aktarma ---

    fun shareText() = withSavedNote { eventChannel.send(EditorEvent.Launch(exporter.shareTextIntent(it))) }

    fun shareFile(format: ExportFormat) = withSavedNote { eventChannel.send(EditorEvent.Launch(exporter.shareIntent(it, format))) }

    fun export(format: ExportFormat, target: Uri) = withSavedNote {
        exporter.export(it, format, target)
        send(EditorEvent.Kind.EXPORTED)
    }

    private fun withSavedNote(block: suspend (Note) -> Unit) = viewModelScope.launch {
        try {
            save()
            notes.get(noteId)?.let { block(it) }
        } catch (error: IOException) {
            Log.w(TAG, "Not dışa aktarılamadı", error)
            send(EditorEvent.Kind.EXPORT_FAILED)
        }
    }

    private fun send(kind: EditorEvent.Kind) { eventChannel.trySend(EditorEvent.Message(kind)) }

    private companion object {
        const val TAG = "EditorViewModel"
        const val SAVE_DELAY_MS = 600L
        const val ANALYSIS_DELAY_MS = 1_200L
        const val MAX_TITLE_LENGTH = 200
    }
}

fun LocalDateTime.toMillis(): Long = atZone(ZoneId.systemDefault()).toInstant().toEpochMilli()
