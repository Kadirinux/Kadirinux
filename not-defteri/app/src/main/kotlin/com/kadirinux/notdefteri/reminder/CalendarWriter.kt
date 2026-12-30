package com.kadirinux.notdefteri.reminder

import android.content.ContentValues
import android.content.Context
import android.provider.CalendarContract.Calendars
import android.provider.CalendarContract.Events
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.util.TimeZone
import javax.inject.Inject

/** Cihaz takvimine etkinlik ekler. Yalnızca kullanıcı "Takvime ekle"ye basınca ve izin verince çağrılır. */
class CalendarWriter @Inject constructor(@param:ApplicationContext private val context: Context) {

    /** @return yazılabilir takvim yoksa false. */
    suspend fun addEvent(title: String, startMs: Long): Boolean = withContext(Dispatchers.IO) {
        val calendarId = findWritableCalendar() ?: return@withContext false
        val values = ContentValues().apply {
            put(Events.CALENDAR_ID, calendarId)
            put(Events.TITLE, title)
            put(Events.DTSTART, startMs)
            put(Events.DTEND, startMs + DEFAULT_DURATION_MS)
            put(Events.EVENT_TIMEZONE, TimeZone.getDefault().id)
        }
        context.contentResolver.insert(Events.CONTENT_URI, values) != null
    }

    private fun findWritableCalendar(): Long? = context.contentResolver.query(
        Calendars.CONTENT_URI,
        arrayOf(Calendars._ID),
        "${Calendars.CALENDAR_ACCESS_LEVEL} >= ? AND ${Calendars.VISIBLE} = 1",
        arrayOf(Calendars.CAL_ACCESS_CONTRIBUTOR.toString()),
        "${Calendars.IS_PRIMARY} DESC, ${Calendars._ID} ASC",
    )?.use { cursor -> if (cursor.moveToFirst()) cursor.getLong(0) else null }

    private companion object {
        const val DEFAULT_DURATION_MS = 60 * 60 * 1000L
    }
}
