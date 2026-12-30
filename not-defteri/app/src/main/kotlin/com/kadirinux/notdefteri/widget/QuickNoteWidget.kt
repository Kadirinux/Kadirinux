package com.kadirinux.notdefteri.widget

import android.appwidget.AppWidgetManager
import android.appwidget.AppWidgetProvider
import android.content.Context
import android.widget.RemoteViews
import com.kadirinux.notdefteri.LaunchAction
import com.kadirinux.notdefteri.R

/** Hızlı not widget'ı. Ana ekranı herkes görebileceği için not içeriği göstermez, yalnızca kısayol sunar. */
class QuickNoteWidget : AppWidgetProvider() {
    override fun onUpdate(context: Context, manager: AppWidgetManager, widgetIds: IntArray) {
        val views = RemoteViews(context.packageName, R.layout.widget_quick_note).apply {
            setOnClickPendingIntent(R.id.widget_new_note, LaunchAction.NewNote.pendingIntent(context))
            setOnClickPendingIntent(R.id.widget_checklist, LaunchAction.NewChecklist.pendingIntent(context))
            setOnClickPendingIntent(R.id.widget_record, LaunchAction.RecordVoice.pendingIntent(context))
        }
        manager.updateAppWidget(widgetIds, views)
    }
}
