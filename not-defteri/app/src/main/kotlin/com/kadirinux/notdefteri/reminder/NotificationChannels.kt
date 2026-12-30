package com.kadirinux.notdefteri.reminder

import android.app.NotificationChannel
import android.app.NotificationManager
import android.content.Context
import androidx.core.content.getSystemService
import com.kadirinux.notdefteri.R

object NotificationChannels {
    const val REMINDERS = "reminders"
    const val RECORDING = "recording"

    fun create(context: Context) {
        context.getSystemService<NotificationManager>()?.createNotificationChannels(
            listOf(
                NotificationChannel(REMINDERS, context.getString(R.string.channel_reminders), NotificationManager.IMPORTANCE_HIGH),
                NotificationChannel(RECORDING, context.getString(R.string.channel_recording), NotificationManager.IMPORTANCE_LOW),
            ),
        )
    }
}
