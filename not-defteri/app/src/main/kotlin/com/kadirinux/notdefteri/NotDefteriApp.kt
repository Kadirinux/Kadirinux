package com.kadirinux.notdefteri

import android.app.Application
import androidx.lifecycle.ProcessLifecycleOwner
import com.kadirinux.notdefteri.data.db.AppDatabase
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.data.security.LockManager
import com.kadirinux.notdefteri.di.ApplicationScope
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.reminder.NotificationChannels
import dagger.Lazy
import dagger.hilt.android.HiltAndroidApp
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import javax.inject.Inject

@HiltAndroidApp
class NotDefteriApp : Application() {
    @Inject lateinit var lockManager: LockManager
    @Inject lateinit var files: AttachmentStore
    // Lazy: veritabanının açılması ilk kareyi geciktirmesin.
    @Inject lateinit var notes: Lazy<NoteRepository>
    @Inject lateinit var database: Lazy<AppDatabase>
    @Inject @ApplicationScope lateinit var scope: CoroutineScope

    override fun onCreate() {
        super.onCreate()
        NotificationChannels.create(this)
        ProcessLifecycleOwner.get().lifecycle.addObserver(lockManager)
        scope.launch(Dispatchers.IO) { cleanUp() }
    }

    private suspend fun cleanUp() {
        files.clearSharedCache()
        notes.get().purgeTrash(olderThan = System.currentTimeMillis() - TRASH_RETENTION_MS)
        files.deleteOrphans(database.get().attachmentDao().allStoredNames().toSet())
    }

    companion object {
        const val TRASH_RETENTION_DAYS = 30
        private const val TRASH_RETENTION_MS = TRASH_RETENTION_DAYS * 24L * 60 * 60 * 1000
    }
}
