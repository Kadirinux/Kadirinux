package com.kadirinux.notdefteri

import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.net.Uri
import androidx.core.content.IntentCompat

/** Uygulamanın dışarıdan (widget, kısayol, bildirim, paylaşım) nasıl açıldığını anlatır. */
sealed interface LaunchAction {
    data object NewNote : LaunchAction
    data object NewChecklist : LaunchAction
    data object RecordVoice : LaunchAction
    data object Command : LaunchAction
    data class OpenNote(val noteId: Long) : LaunchAction
    data class SharedText(val subject: String?, val text: String) : LaunchAction
    data class SharedFiles(val uris: List<Uri>) : LaunchAction

    fun intent(context: Context): Intent {
        val action = when (this) {
            NewNote -> ACTION_NEW_NOTE
            NewChecklist -> ACTION_NEW_CHECKLIST
            RecordVoice -> ACTION_RECORD
            Command -> ACTION_COMMAND
            is OpenNote -> ACTION_OPEN_NOTE
            is SharedText, is SharedFiles -> error("Paylaşımlar yalnızca dışarıdan gelir")
        }
        return Intent(context, MainActivity::class.java).setAction(action)
            .putExtra(EXTRA_NOTE_ID, (this as? OpenNote)?.noteId ?: 0L)
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP or Intent.FLAG_ACTIVITY_SINGLE_TOP)
    }

    fun pendingIntent(context: Context, requestCode: Int = 0): PendingIntent = PendingIntent.getActivity(
        context,
        requestCode,
        intent(context),
        PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE,
    )

    companion object {
        private const val PREFIX = "com.kadirinux.notdefteri."
        private const val ACTION_NEW_NOTE = PREFIX + "NEW_NOTE"
        private const val ACTION_NEW_CHECKLIST = PREFIX + "NEW_CHECKLIST"
        private const val ACTION_RECORD = PREFIX + "RECORD"
        private const val ACTION_COMMAND = PREFIX + "COMMAND"
        private const val ACTION_OPEN_NOTE = PREFIX + "OPEN_NOTE"
        private const val EXTRA_NOTE_ID = "note_id"
        private const val MAX_SHARED_TEXT = 200_000

        fun from(intent: Intent): LaunchAction? = when (intent.action) {
            ACTION_NEW_NOTE -> NewNote
            ACTION_NEW_CHECKLIST -> NewChecklist
            ACTION_RECORD -> RecordVoice
            ACTION_COMMAND -> Command
            ACTION_OPEN_NOTE -> intent.getLongExtra(EXTRA_NOTE_ID, 0).takeIf { it > 0 }?.let(::OpenNote)
            Intent.ACTION_SEND -> sharedContent(intent)
            Intent.ACTION_SEND_MULTIPLE ->
                IntentCompat.getParcelableArrayListExtra(intent, Intent.EXTRA_STREAM, Uri::class.java)
                    ?.filter(::isExternal)?.takeIf { it.isNotEmpty() }?.let(::SharedFiles)
            else -> null
        }

        private fun sharedContent(intent: Intent): LaunchAction? {
            val stream = IntentCompat.getParcelableExtra(intent, Intent.EXTRA_STREAM, Uri::class.java)
            if (stream != null) return if (isExternal(stream)) SharedFiles(listOf(stream)) else null
            val text = intent.getStringExtra(Intent.EXTRA_TEXT)?.take(MAX_SHARED_TEXT) ?: return null
            return SharedText(intent.getStringExtra(Intent.EXTRA_SUBJECT), text)
        }

        /** file:// adresi kabul edilmez: başka bir uygulama bize kendi özel dosyalarımızı okutabilirdi. */
        private fun isExternal(uri: Uri): Boolean =
            uri.scheme == "content" && uri.authority != "com.kadirinux.notdefteri.files"
    }
}
