package com.kadirinux.notdefteri.domain.usecase

import com.kadirinux.notdefteri.core.nlu.CommandParser
import com.kadirinux.notdefteri.core.nlu.NoteCommand
import com.kadirinux.notdefteri.core.nlu.NoteTarget
import com.kadirinux.notdefteri.core.nlu.TitleMatcher
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.core.text.RichTextEditing
import com.kadirinux.notdefteri.domain.model.Note
import com.kadirinux.notdefteri.domain.repository.FolderRepository
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.domain.repository.ReminderRepository
import com.kadirinux.notdefteri.domain.repository.TagRepository
import java.time.LocalDateTime
import java.time.ZoneId
import javax.inject.Inject

/** Komutun çalıştırılmadan önceki hali. */
sealed interface CommandPlan {
    /** Komut anlaşılamadı. */
    data object NotUnderstood : CommandPlan
    data class NoteNotFound(val query: String) : CommandPlan
    /** Not içeriği kilitliyken komutla değiştirilemez. */
    data class NoteIsLocked(val note: Note) : CommandPlan
    data class Search(val query: String) : CommandPlan
    /**
     * Uygulanmaya hazır komut. [candidates] birden fazlaysa kullanıcı hangi notu kastettiğini seçer.
     * Mevcut bir notu değiştiren her komut onay ister.
     */
    data class Ready(val command: NoteCommand, val candidates: List<Note>, val needsConfirmation: Boolean) : CommandPlan
}

/** Uygulanmış komut ve onu geri alan işlem. */
class ExecutedCommand(val command: NoteCommand, val noteId: Long?, val noteTitle: String, val undo: suspend () -> Unit)

class CommandRunner @Inject constructor(
    private val notes: NoteRepository,
    private val folders: FolderRepository,
    private val tags: TagRepository,
    private val reminders: ReminderRepository,
) {
    suspend fun plan(input: String, currentNoteId: Long?, now: LocalDateTime = LocalDateTime.now()): CommandPlan {
        val command = CommandParser.parse(input, now) ?: return CommandPlan.NotUnderstood
        if (command is NoteCommand.Search) return CommandPlan.Search(command.query)
        val target = command.target ?: return CommandPlan.Ready(command, emptyList(), needsConfirmation = false)
        val candidates = resolve(target, currentNoteId)
        val first = candidates.firstOrNull() ?: return CommandPlan.NoteNotFound((target as? NoteTarget.ByTitle)?.query.orEmpty())
        val changesContent = command is NoteCommand.Append || command is NoteCommand.Rename
        if (changesContent && candidates.size == 1 && first.isLocked) return CommandPlan.NoteIsLocked(first)
        return CommandPlan.Ready(command, candidates, needsConfirmation = true)
    }

    private suspend fun resolve(target: NoteTarget, currentNoteId: Long?): List<Note> {
        val active = notes.getActive()
        return when (target) {
            NoteTarget.Current -> listOfNotNull(active.firstOrNull { it.id == currentNoteId })
            NoteTarget.MostRecent -> listOfNotNull(active.maxByOrNull { it.updatedAt })
            is NoteTarget.ByTitle -> {
                val matches = TitleMatcher.rank(target.query, active, Note::displayTitle)
                val best = matches.firstOrNull()?.score ?: return emptyList()
                // Puanı en iyiye çok yakın olanlar belirsizdir; seçimi kullanıcı yapar.
                matches.filter { best - it.score < AMBIGUITY_MARGIN }.take(MAX_CANDIDATES).map { it.item }
            }
        }
    }

    suspend fun execute(command: NoteCommand, note: Note?): ExecutedCommand = when (command) {
        is NoteCommand.Create -> create(command)
        is NoteCommand.Remind -> remind(command)
        is NoteCommand.Search -> error("Arama komutu çalıştırılmaz, arama ekranına yönlendirilir")
        else -> change(command, requireNotNull(note) { "Bu komut bir not gerektirir" })
    }

    private suspend fun create(command: NoteCommand.Create): ExecutedCommand {
        val folderId = command.folder?.let { folders.getOrCreate(it).id }
        val body = if (command.isChecklist) RichText(RichText.UNCHECKED) else RichText()
        val id = notes.create(command.title.replaceFirstChar(Char::titlecase), body, folderId)
        return ExecutedCommand(command, id, command.title) { notes.deleteForever(id) }
    }

    private suspend fun remind(command: NoteCommand.Remind): ExecutedCommand {
        val at = command.at.atZone(ZoneId.systemDefault()).toInstant().toEpochMilli()
        val reminder = reminders.create(noteId = null, title = command.title, at = at)
        return ExecutedCommand(command, null, command.title) { reminders.delete(reminder.id) }
    }

    private suspend fun change(command: NoteCommand, note: Note): ExecutedCommand {
        val undo: suspend () -> Unit = when (command) {
            is NoteCommand.Delete -> {
                notes.moveToTrash(note.id);
                { notes.restore(note.id) }
            }
            is NoteCommand.Move -> {
                notes.setFolder(note.id, folders.getOrCreate(command.folder).id);
                { notes.setFolder(note.id, note.folderId) }
            }
            is NoteCommand.Append -> {
                notes.updateContent(note.id, note.title, appendItem(note.body, command.text));
                { notes.updateContent(note.id, note.title, note.body) }
            }
            is NoteCommand.Rename -> {
                notes.updateContent(note.id, command.newTitle, note.body);
                { notes.updateContent(note.id, note.title, note.body) }
            }
            is NoteCommand.Pin -> {
                notes.setPinned(note.id, command.pinned);
                { notes.setPinned(note.id, note.isPinned) }
            }
            is NoteCommand.Tag -> {
                val hadTag = note.tags.map { it.id }.toSet()
                val tag = tags.addToNote(note.id, command.tag);
                { if (tag.id !in hadTag) tags.removeFromNote(note.id, tag.id) }
            }
            is NoteCommand.Create, is NoteCommand.Remind, is NoteCommand.Search -> error("Not hedefi olmayan komut")
        }
        return ExecutedCommand(command, note.id, note.displayTitle(), undo)
    }

    /** Listeye eklenen öğe, listenin son satırıyla aynı türde (madde ya da onay kutusu) olur. */
    private fun appendItem(body: RichText, text: String): RichText {
        val lastLine = body.text.lines().lastOrNull(String::isNotBlank).orEmpty()
        val prefix = when (val existing = RichTextEditing.linePrefix(lastLine)) {
            RichText.CHECKED -> RichText.UNCHECKED
            else -> existing.orEmpty()
        }
        // "☐ " gibi boş bir son madde varsa yenisini eklemek yerine onu doldur.
        if (prefix.isNotEmpty() && lastLine == prefix && body.text.endsWith(prefix)) return RichText(body.text + text, body.spans)
        return RichTextEditing.append(body, RichText(prefix + text))
    }

    private val NoteCommand.target: NoteTarget?
        get() = when (this) {
            is NoteCommand.Append -> target
            is NoteCommand.Delete -> target
            is NoteCommand.Move -> target
            is NoteCommand.Pin -> target
            is NoteCommand.Rename -> target
            is NoteCommand.Tag -> target
            is NoteCommand.Create, is NoteCommand.Remind, is NoteCommand.Search -> null
        }

    private companion object {
        const val AMBIGUITY_MARGIN = 0.08
        const val MAX_CANDIDATES = 5
    }
}

/** Başlık boşsa ilk dolu satır; kilitli notta içerik sızmasın diye boş metin. */
fun Note.displayTitle(): String = title.ifBlank {
    if (isLocked) "" else body.text.lineSequence().map { line ->
        RichText.LINE_PREFIXES.fold(line) { value, prefix -> value.removePrefix(prefix) }.trim()
    }.firstOrNull(String::isNotEmpty).orEmpty().take(80)
}
