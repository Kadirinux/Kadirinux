package com.kadirinux.notdefteri.data.security

import android.os.SystemClock
import androidx.lifecycle.DefaultLifecycleObserver
import androidx.lifecycle.LifecycleOwner
import com.kadirinux.notdefteri.core.security.PinPolicy
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.di.ApplicationScope
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import javax.inject.Inject
import javax.inject.Singleton

sealed interface PinResult {
    data object Correct : PinResult
    data object Wrong : PinResult
    data class Blocked(val remainingMs: Long) : PinResult
}

enum class LockState { UNKNOWN, LOCKED, UNLOCKED }

/** Uygulama kilidinin durumunu yönetir. Süreç arka plana geçince süre sayar. */
@Singleton
class LockManager @Inject constructor(
    private val settings: SettingsRepository,
    @param:ApplicationScope private val scope: CoroutineScope,
) : DefaultLifecycleObserver {
    // Ayarlar okunana kadar UNKNOWN: notlar kilit kontrolünden önce bir an bile görünmemeli.
    private val mutableState = MutableStateFlow(LockState.UNKNOWN)
    val state: StateFlow<LockState> = mutableState.asStateFlow()
    private var backgroundedAt: Long? = null

    override fun onStart(owner: LifecycleOwner) {
        val awayMs = backgroundedAt?.let { SystemClock.elapsedRealtime() - it }
        backgroundedAt = null
        if (awayMs != null && mutableState.value == LockState.UNLOCKED) mutableState.value = LockState.UNKNOWN
        val wasLocked = mutableState.value == LockState.LOCKED
        scope.launch {
            val current = settings.current()
            val mustLock = current.isLockEnabled && (wasLocked || awayMs == null || awayMs >= current.lockAfterMs)
            mutableState.compareAndSet(LockState.UNKNOWN, if (mustLock) LockState.LOCKED else LockState.UNLOCKED)
        }
    }

    override fun onStop(owner: LifecycleOwner) {
        backgroundedAt = SystemClock.elapsedRealtime()
    }

    fun unlock() {
        mutableState.value = LockState.UNLOCKED
    }

    suspend fun verifyPin(pin: String): PinResult = withContext(Dispatchers.Default) {
        val current = settings.current()
        val expected = current.pin ?: return@withContext PinResult.Correct
        val now = System.currentTimeMillis()
        val remaining = current.pinBlockedUntil - now
        if (remaining > 0) return@withContext PinResult.Blocked(remaining)
        if (expected.matches(pin)) {
            settings.setPinFailures(0, 0)
            return@withContext PinResult.Correct
        }
        val attempts = current.failedPinAttempts + 1
        val delayMs = PinPolicy.lockoutMs(attempts)
        settings.setPinFailures(attempts, if (delayMs > 0) now + delayMs else 0)
        if (delayMs > 0) PinResult.Blocked(delayMs) else PinResult.Wrong
    }
}
