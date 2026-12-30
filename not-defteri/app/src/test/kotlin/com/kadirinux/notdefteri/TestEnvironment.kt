package com.kadirinux.notdefteri

import android.content.Context
import androidx.room.Room
import androidx.test.core.app.ApplicationProvider
import com.kadirinux.notdefteri.data.db.AppDatabase
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.data.repository.AttachmentRepositoryImpl
import com.kadirinux.notdefteri.data.repository.FolderRepositoryImpl
import com.kadirinux.notdefteri.data.repository.NoteRepositoryImpl
import com.kadirinux.notdefteri.data.repository.ReminderRepositoryImpl
import com.kadirinux.notdefteri.data.repository.TagRepositoryImpl
import com.kadirinux.notdefteri.data.security.KeyProvider
import com.kadirinux.notdefteri.data.security.NoteBodyCipher
import com.kadirinux.notdefteri.domain.model.Reminder
import com.kadirinux.notdefteri.domain.usecase.CommandRunner
import com.kadirinux.notdefteri.export.BackupManager
import com.kadirinux.notdefteri.reminder.AlarmScheduler
import javax.crypto.SecretKey
import javax.crypto.spec.SecretKeySpec

/** Keystore ve SQLCipher JVM'de çalışmaz; testlerde sabit anahtar ve bellekteki düz veritabanı kullanılır. */
private class FixedKeys(private val seed: Byte) : KeyProvider {
    override fun key(purpose: KeyProvider.Purpose): SecretKey =
        SecretKeySpec(ByteArray(32) { (it + purpose.ordinal + seed).toByte() }, "AES")
}

class RecordingAlarms : AlarmScheduler {
    val scheduled = mutableMapOf<Long, Reminder>()
    override fun schedule(reminder: Reminder) { scheduled[reminder.id] = reminder }
    override fun cancel(reminderId: Long) { scheduled.remove(reminderId) }
}

/** Gerçek veri katmanı, sahte anahtar ve alarmla. [seed] farklıysa başka bir cihaz gibi davranır. */
class TestEnvironment(seed: Byte = 1) : AutoCloseable {
    private val context: Context = ApplicationProvider.getApplicationContext()
    private val keys = FixedKeys(seed)
    val database = Room.inMemoryDatabaseBuilder(context, AppDatabase::class.java).build()
    val alarms = RecordingAlarms()
    val files = AttachmentStore(context, keys)
    val notes = NoteRepositoryImpl(database, NoteBodyCipher(keys), files, alarms)
    val folders = FolderRepositoryImpl(database)
    val tags = TagRepositoryImpl(database)
    val attachments = AttachmentRepositoryImpl(database, files)
    val reminders = ReminderRepositoryImpl(database, alarms)
    val commands = CommandRunner(notes, folders, tags, reminders)
    val backups = BackupManager(context, database, notes, folders, tags, attachments, reminders, files)

    override fun close() = database.close()
}
