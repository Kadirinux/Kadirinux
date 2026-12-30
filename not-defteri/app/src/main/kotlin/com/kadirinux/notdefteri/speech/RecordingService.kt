package com.kadirinux.notdefteri.speech

import android.app.Notification
import android.app.Service
import android.content.Context
import android.content.Intent
import android.content.pm.ServiceInfo
import android.os.IBinder
import androidx.core.app.NotificationCompat
import androidx.core.app.ServiceCompat
import androidx.core.content.ContextCompat
import com.kadirinux.notdefteri.LaunchAction
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.reminder.NotificationChannels
import dagger.hilt.android.AndroidEntryPoint
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.cancel
import kotlinx.coroutines.launch
import javax.inject.Inject

/** Ekran kapalıyken de (ör. ders boyunca) kaydın sürmesi için ön plan servisi. */
@AndroidEntryPoint
class RecordingService : Service() {
    @Inject lateinit var recorder: VoiceRecorder
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.Default)
    private var isRunning = false

    override fun onBind(intent: Intent?): IBinder? = null

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        val noteId = intent?.getLongExtra(EXTRA_NOTE_ID, 0) ?: 0
        ServiceCompat.startForeground(this, NOTIFICATION_ID, notification(noteId), ServiceInfo.FOREGROUND_SERVICE_TYPE_MICROPHONE)
        if (noteId == 0L) {
            stopSelf()
        } else if (!isRunning) {
            isRunning = true
            scope.launch {
                recorder.record(noteId)
                ServiceCompat.stopForeground(this@RecordingService, ServiceCompat.STOP_FOREGROUND_REMOVE)
                stopSelf()
            }
        }
        return START_NOT_STICKY
    }

    override fun onDestroy() {
        scope.cancel()
        super.onDestroy()
    }

    private fun notification(noteId: Long): Notification =
        NotificationCompat.Builder(this, NotificationChannels.RECORDING)
            .setSmallIcon(R.drawable.ic_notification)
            .setContentTitle(getString(R.string.recording_notification_title))
            .setContentText(getString(R.string.recording_notification_text))
            .setContentIntent(LaunchAction.OpenNote(noteId).pendingIntent(this, NOTIFICATION_ID))
            .setOngoing(true)
            .build()

    companion object {
        private const val NOTIFICATION_ID = Int.MAX_VALUE
        private const val EXTRA_NOTE_ID = "note_id"

        fun start(context: Context, noteId: Long) = ContextCompat.startForegroundService(
            context,
            Intent(context, RecordingService::class.java).putExtra(EXTRA_NOTE_ID, noteId),
        )
    }
}
