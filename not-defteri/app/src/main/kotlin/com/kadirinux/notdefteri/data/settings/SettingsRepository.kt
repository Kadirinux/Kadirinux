package com.kadirinux.notdefteri.data.settings

import androidx.datastore.core.DataStore
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.booleanPreferencesKey
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.intPreferencesKey
import androidx.datastore.preferences.core.longPreferencesKey
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.core.stringSetPreferencesKey
import com.kadirinux.notdefteri.core.security.PinHash
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.map
import java.util.Base64
import javax.inject.Inject
import javax.inject.Singleton

enum class ThemeMode { SYSTEM, LIGHT, DARK }

enum class SpeechLanguage(val modelName: String) {
    TURKISH("vosk-model-small-tr-0.3"),
    ENGLISH("vosk-model-small-en-us-0.15"),
}

data class AppSettings(
    val theme: ThemeMode = ThemeMode.SYSTEM,
    val pin: PinHash? = null,
    val isBiometricEnabled: Boolean = false,
    val lockAfterMs: Long = 60_000,
    val failedPinAttempts: Int = 0,
    val pinBlockedUntil: Long = 0,
    val areSuggestionsEnabled: Boolean = true,
    val speechLanguage: SpeechLanguage? = null,
    val isNoiseSuppressionEnabled: Boolean = false,
) {
    val isLockEnabled: Boolean get() = pin != null
}

@Singleton
class SettingsRepository @Inject constructor(private val store: DataStore<Preferences>) {
    val settings: Flow<AppSettings> = store.data.map { it.toSettings() }

    suspend fun current(): AppSettings = settings.first()

    suspend fun setTheme(theme: ThemeMode) = update { it[THEME] = theme.name }

    suspend fun setPin(pin: PinHash?) = update {
        if (pin == null) {
            it.remove(PIN_SALT)
            it.remove(PIN_HASH)
            it.remove(BIOMETRIC)
        } else {
            it[PIN_SALT] = Base64.getEncoder().encodeToString(pin.salt)
            it[PIN_HASH] = Base64.getEncoder().encodeToString(pin.hash)
        }
        it.remove(FAILED_ATTEMPTS)
        it.remove(BLOCKED_UNTIL)
    }

    suspend fun setBiometricEnabled(isEnabled: Boolean) = update { it[BIOMETRIC] = isEnabled }

    suspend fun setLockAfter(milliseconds: Long) = update { it[LOCK_AFTER] = milliseconds }

    suspend fun setPinFailures(attempts: Int, blockedUntil: Long) = update {
        it[FAILED_ATTEMPTS] = attempts
        it[BLOCKED_UNTIL] = blockedUntil
    }

    suspend fun setSuggestionsEnabled(isEnabled: Boolean) = update { it[SUGGESTIONS] = isEnabled }

    suspend fun setSpeechLanguage(language: SpeechLanguage) = update { it[SPEECH_LANGUAGE] = language.name }

    suspend fun setNoiseSuppressionEnabled(isEnabled: Boolean) = update { it[NOISE_SUPPRESSION] = isEnabled }

    val dismissedSuggestions: Flow<Set<String>> = store.data.map { it[DISMISSED].orEmpty() }

    suspend fun dismissSuggestion(noteId: Long, key: String) = update { preferences ->
        // Liste sınırsız büyümesin diye en fazla son kayıtlar tutulur.
        preferences[DISMISSED] = (preferences[DISMISSED].orEmpty().toList() + "$noteId:$key").takeLast(MAX_DISMISSED).toSet()
    }

    private suspend fun update(block: (androidx.datastore.preferences.core.MutablePreferences) -> Unit) {
        store.edit { block(it) }
    }

    private fun Preferences.toSettings(): AppSettings {
        val salt = this[PIN_SALT]
        val hash = this[PIN_HASH]
        val decoder = Base64.getDecoder()
        return AppSettings(
            theme = ThemeMode.entries.firstOrNull { it.name == this[THEME] } ?: ThemeMode.SYSTEM,
            pin = if (salt != null && hash != null) PinHash(decoder.decode(salt), decoder.decode(hash)) else null,
            isBiometricEnabled = this[BIOMETRIC] ?: false,
            lockAfterMs = this[LOCK_AFTER] ?: 60_000,
            failedPinAttempts = this[FAILED_ATTEMPTS] ?: 0,
            pinBlockedUntil = this[BLOCKED_UNTIL] ?: 0,
            areSuggestionsEnabled = this[SUGGESTIONS] ?: true,
            speechLanguage = SpeechLanguage.entries.firstOrNull { it.name == this[SPEECH_LANGUAGE] },
            isNoiseSuppressionEnabled = this[NOISE_SUPPRESSION] ?: false,
        )
    }

    private companion object {
        const val MAX_DISMISSED = 500
        val THEME = stringPreferencesKey("theme")
        val PIN_SALT = stringPreferencesKey("pin_salt")
        val PIN_HASH = stringPreferencesKey("pin_hash")
        val BIOMETRIC = booleanPreferencesKey("biometric")
        val LOCK_AFTER = longPreferencesKey("lock_after")
        val FAILED_ATTEMPTS = intPreferencesKey("failed_attempts")
        val BLOCKED_UNTIL = longPreferencesKey("blocked_until")
        val SUGGESTIONS = booleanPreferencesKey("suggestions")
        val SPEECH_LANGUAGE = stringPreferencesKey("speech_language")
        val NOISE_SUPPRESSION = booleanPreferencesKey("noise_suppression")
        val DISMISSED = stringSetPreferencesKey("dismissed_suggestions")
    }
}
