package com.kadirinux.notdefteri.speech

import android.content.Context
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.data.settings.SpeechLanguage
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import org.vosk.Model
import java.io.File
import java.util.Locale
import javax.inject.Inject
import javax.inject.Singleton

/** APK'ya gömülü Vosk modellerini cihaza açar ve bellekte tutar. */
@Singleton
class SpeechModels @Inject constructor(
    @param:ApplicationContext private val context: Context,
    private val settings: SettingsRepository,
) {
    private val mutex = Mutex()
    private var loaded: Pair<SpeechLanguage, Model>? = null

    suspend fun preferredLanguage(): SpeechLanguage = settings.current().speechLanguage ?: defaultLanguage()

    /**
     * Modeli döndürür. Önceki model kapatılmaz: o sırada başka bir tanıma onu kullanıyor olabilir.
     * Aynı anda en fazla iki dil modeli bellekte olabilir.
     */
    suspend fun load(language: SpeechLanguage): Model = mutex.withLock {
        loaded?.takeIf { it.first == language }?.second ?: withContext(Dispatchers.IO) {
            Model(extract(language).path).also { loaded = language to it }
        }
    }

    private fun extract(language: SpeechLanguage): File {
        val target = File(context.noBackupFilesDir, "speech/${language.modelName}")
        val marker = File(target, ".complete")
        if (marker.exists()) return target
        target.deleteRecursively()
        val assetRoot = "speech/${language.modelName}"
        val names = context.assets.open("$assetRoot/files.txt").bufferedReader().use { it.readLines() }
        for (name in names.filter(String::isNotBlank)) {
            val file = File(target, name).apply { parentFile?.mkdirs() }
            context.assets.open("$assetRoot/$name").use { input -> file.outputStream().use { input.copyTo(it) } }
        }
        marker.createNewFile()
        return target
    }

    companion object {
        fun defaultLanguage(): SpeechLanguage =
            if (Locale.getDefault().language == "tr") SpeechLanguage.TURKISH else SpeechLanguage.ENGLISH
    }
}
