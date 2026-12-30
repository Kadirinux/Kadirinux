package com.kadirinux.notdefteri.reminder

import android.app.PendingIntent
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import androidx.core.app.NotificationCompat
import androidx.core.app.NotificationManagerCompat
import com.kadirinux.notdefteri.LaunchAction
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.di.ApplicationScope
import com.kadirinux.notdefteri.domain.repository.ReminderRepository
import dagger.hilt.android.AndroidEntryPoint
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.launch
import javax.inject.Inject

@AndroidEntryPoint
class ReminderReceiver : BroadcastReceiver() {
    @Inject lateinit var reminders: ReminderRepository
    @Inject @ApplicationScope lateinit var scope: CoroutineScope

    override fun onReceive(context: Context, intent: Intent) {
        val reminderId = intent.getLongExtra(EXTRA_REMINDER_ID, 0)
        when (intent.action) {
            ACTION_FIRE -> showNotification(context, intent, reminderId)
            ACTION_COMPLETE -> {
                NotificationManagerCompat.from(context).cancel(reminderId.toInt())
                runAsync { reminders.complete(reminderId) }
            }
            Intent.ACTION_BOOT_COMPLETED, Intent.ACTION_MY_PACKAGE_REPLACED, Intent.ACTION_TIME_CHANGED ->
                runAsync { reminders.rescheduleAll() }
        }
    }

    private fun runAsync(block: suspend () -> Unit) {
        val pending = goAsync()
        scope.launch {
            try {
                block()
            } finally {
                pending.finish()
            }
        }
    }

    private fun showNotification(context: Context, intent: Intent, reminderId: Long) {
        val manager = NotificationManagerCompat.from(context)
        if (!manager.areNotificationsEnabled()) return // Hatırlatıcı listede bekleyen olarak kalır.
        val open = LaunchAction.OpenNote(intent.getLongExtra(EXTRA_NOTE_ID, 0)).pendingIntent(context, reminderId.toInt())
        val complete = PendingIntent.getBroadcast(
            context,
            reminderId.toInt(),
            Intent(context, ReminderReceiver::class.java).setAction(ACTION_COMPLETE).putExtra(EXTRA_REMINDER_ID, reminderId),
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE,
        )
        val notification = NotificationCompat.Builder(context, NotificationChannels.REMINDERS)
            .setSmallIcon(R.drawable.ic_notification)
            .setContentTitle(context.getString(R.string.reminder_notification_title))
            .setContentText(intent.getStringExtra(EXTRA_TITLE))
            .setPriority(NotificationCompat.PRIORITY_HIGH)
            .setCategory(NotificationCompat.CATEGORY_REMINDER)
            // Kilit ekranında içerik gizlenir.
            .setVisibility(NotificationCompat.VISIBILITY_PRIVATE)
            .setContentIntent(open)
            .setAutoCancel(true)
            .addAction(0, context.getString(R.string.reminder_mark_done), complete)
            .build()
        try {
            manager.notify(reminderId.toInt(), notification)
        } catch (_: SecurityException) {
            // İzin, kontrol ile gösterim arasında geri alınabilir; hatırlatıcı listede kalır.
        }
    }

    companion object {
        const val ACTION_FIRE = "com.kadirinux.notdefteri.REMINDER_FIRE"
        const val ACTION_COMPLETE = "com.kadirinux.notdefteri.REMINDER_COMPLETE"
        const val EXTRA_REMINDER_ID = "reminder_id"
        const val EXTRA_TITLE = "title"
        const val EXTRA_NOTE_ID = "note_id"
    }
}
