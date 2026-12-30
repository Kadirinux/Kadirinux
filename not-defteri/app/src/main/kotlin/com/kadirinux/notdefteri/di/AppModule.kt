package com.kadirinux.notdefteri.di

import android.content.Context
import androidx.datastore.core.DataStore
import androidx.datastore.preferences.core.PreferenceDataStoreFactory
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.preferencesDataStoreFile
import androidx.room.Room
import com.kadirinux.notdefteri.data.db.AppDatabase
import com.kadirinux.notdefteri.data.repository.AttachmentRepositoryImpl
import com.kadirinux.notdefteri.data.repository.FolderRepositoryImpl
import com.kadirinux.notdefteri.data.repository.NoteRepositoryImpl
import com.kadirinux.notdefteri.data.repository.ReminderRepositoryImpl
import com.kadirinux.notdefteri.data.repository.TagRepositoryImpl
import com.kadirinux.notdefteri.data.security.KeyProvider
import com.kadirinux.notdefteri.data.security.KeyVault
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import com.kadirinux.notdefteri.domain.repository.FolderRepository
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.domain.repository.ReminderRepository
import com.kadirinux.notdefteri.domain.repository.TagRepository
import com.kadirinux.notdefteri.reminder.AlarmScheduler
import com.kadirinux.notdefteri.reminder.SystemAlarmScheduler
import dagger.Binds
import dagger.Module
import dagger.Provides
import dagger.hilt.InstallIn
import dagger.hilt.android.qualifiers.ApplicationContext
import dagger.hilt.components.SingletonComponent
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import net.zetetic.database.sqlcipher.SupportOpenHelperFactory
import javax.inject.Qualifier
import javax.inject.Singleton

/** Ekran kapansa da tamamlanması gereken işler (ör. son kayıt) için. */
@Qualifier
@Retention(AnnotationRetention.BINARY)
annotation class ApplicationScope

@Module
@InstallIn(SingletonComponent::class)
object ProvidersModule {
    @Provides
    @Singleton
    @ApplicationScope
    fun applicationScope(): CoroutineScope = CoroutineScope(SupervisorJob() + Dispatchers.Default)

    @Provides
    @Singleton
    fun database(@ApplicationContext context: Context, keys: KeyProvider): AppDatabase {
        System.loadLibrary("sqlcipher")
        val passphrase = keys.key(KeyProvider.Purpose.DATABASE).encoded
        return Room.databaseBuilder(context, AppDatabase::class.java, "notes.db")
            .openHelperFactory(SupportOpenHelperFactory(passphrase))
            .build()
    }

    @Provides
    @Singleton
    fun dataStore(@ApplicationContext context: Context): DataStore<Preferences> =
        PreferenceDataStoreFactory.create { context.preferencesDataStoreFile("settings") }
}

@Module
@InstallIn(SingletonComponent::class)
interface BindingsModule {
    @Binds fun keyProvider(value: KeyVault): KeyProvider
    @Binds fun alarmScheduler(value: SystemAlarmScheduler): AlarmScheduler
    @Binds fun noteRepository(value: NoteRepositoryImpl): NoteRepository
    @Binds fun folderRepository(value: FolderRepositoryImpl): FolderRepository
    @Binds fun tagRepository(value: TagRepositoryImpl): TagRepository
    @Binds fun attachmentRepository(value: AttachmentRepositoryImpl): AttachmentRepository
    @Binds fun reminderRepository(value: ReminderRepositoryImpl): ReminderRepository
}
