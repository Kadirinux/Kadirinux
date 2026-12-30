package com.kadirinux.notdefteri.ui.navigation

import android.util.Log
import androidx.lifecycle.ViewModel
import com.kadirinux.notdefteri.LaunchAction
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.core.text.WebClipParser
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.export.DocumentImporter
import dagger.hilt.android.lifecycle.HiltViewModel
import java.io.IOException
import javax.inject.Inject

/** Dışarıdan gelen isteği gerekiyorsa not oluşturarak açılacak ekrana çevirir. */
@HiltViewModel
class LaunchViewModel @Inject constructor(
    private val notes: NoteRepository,
    private val importer: DocumentImporter,
) : ViewModel() {
    suspend fun routeFor(action: LaunchAction): Any = when (action) {
        LaunchAction.NewNote -> EditorRoute(notes.create())
        LaunchAction.NewChecklist -> EditorRoute(notes.create(body = RichText(RichText.UNCHECKED)))
        LaunchAction.RecordVoice -> RecorderRoute(notes.create())
        LaunchAction.Command -> CommandRoute(listen = true)
        is LaunchAction.OpenNote -> if (notes.get(action.noteId) != null) EditorRoute(action.noteId) else RemindersRoute
        is LaunchAction.SharedText -> EditorRoute(createFromText(action))
        is LaunchAction.SharedFiles -> EditorRoute(createFromFiles(action))
    }

    private suspend fun createFromText(action: LaunchAction.SharedText): Long {
        val clip = WebClipParser.parse(action.subject, action.text)
            ?: return notes.create(action.subject.orEmpty(), RichText(action.text))
        val body = listOf(clip.summary, clip.url).filter(String::isNotBlank).joinToString("\n\n")
        return notes.create(clip.title, RichText(body))
    }

    private suspend fun createFromFiles(action: LaunchAction.SharedFiles): Long {
        val text = action.uris.singleOrNull()?.let { uri -> tryImport { importer.extractText(uri) } }
        val noteId = notes.create(text?.title.orEmpty(), text?.body ?: RichText())
        action.uris.forEach { uri -> tryImport { importer.attach(noteId, uri) } }
        return noteId
    }

    /** Bir dosya okunamazsa diğerleri yine de alınır. */
    private suspend fun <T> tryImport(block: suspend () -> T): T? = try {
        block()
    } catch (error: IOException) {
        Log.w("LaunchViewModel", "Paylaşılan dosya alınamadı", error)
        null
    } catch (error: SecurityException) {
        Log.w("LaunchViewModel", "Paylaşılan dosyaya erişim yok", error)
        null
    }
}
