package com.kadirinux.notdefteri.reminder

import android.app.AlarmManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.os.Build
import androidx.core.app.AlarmManagerCompat
import androidx.core.content.getSystemService
import com.kadirinux.notdefteri.domain.model.Reminder
import dagger.hilt.android.qualifiers.ApplicationContext
import javax.inject.Inject
import javax.inject.Singleton

interface AlarmScheduler {
    fun schedule(reminder: Reminder)
    fun cancel(reminderId: Long)
}

@Singleton
class SystemAlarmScheduler @Inject constructor(@param:ApplicationContext private val context: Context) : AlarmScheduler {
    private val alarmManager = checkNotNull(context.getSystemService<AlarmManager>())

    /** Kesin alarm izni yoksa sistem hatırlatıcıyı birkaç dakika kaydırabilir; yine de çalışır. */
    fun canScheduleExact(): Boolean = Build.VERSION.SDK_INT < Build.VERSION_CODES.S || alarmManager.canScheduleExactAlarms()

    override fun schedule(reminder: Reminder) {
        val intent = pendingIntent(reminder.id, reminder.title, reminder.noteId)
        if (canScheduleExact()) {
            AlarmManagerCompat.setExactAndAllowWhileIdle(alarmManager, AlarmManager.RTC_WAKEUP, reminder.at, intent)
        } else {
            AlarmManagerCompat.setAndAllowWhileIdle(alarmManager, AlarmManager.RTC_WAKEUP, reminder.at, intent)
        }
    }

    override fun cancel(reminderId: Long) = alarmManager.cancel(pendingIntent(reminderId, "", null))

    private fun pendingIntent(id: Long, title: String, noteId: Long?): PendingIntent {
        val intent = Intent(context, ReminderReceiver::class.java)
            .setAction(ReminderReceiver.ACTION_FIRE)
            .putExtra(ReminderReceiver.EXTRA_REMINDER_ID, id)
            .putExtra(ReminderReceiver.EXTRA_TITLE, title)
            .putExtra(ReminderReceiver.EXTRA_NOTE_ID, noteId ?: 0L)
        return PendingIntent.getBroadcast(
            context,
            id.toInt(),
            intent,
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE,
        )
    }
}
