package com.kadirinux.notdefteri

import android.content.Intent
import android.os.Bundle
import android.view.WindowManager
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.appcompat.app.AppCompatActivity
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.core.view.WindowCompat
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.kadirinux.notdefteri.data.security.LockManager
import com.kadirinux.notdefteri.data.security.LockState
import com.kadirinux.notdefteri.data.settings.AppSettings
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.ui.lock.PinGate
import com.kadirinux.notdefteri.ui.navigation.AppNavigation
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.NotDefteriTheme
import dagger.hilt.android.AndroidEntryPoint
import kotlinx.coroutines.flow.MutableStateFlow
import javax.inject.Inject

/** AppCompatActivity: BiometricPrompt ve uygulama içi dil seçimi (API 26+) bunu gerektirir. */
@AndroidEntryPoint
class MainActivity : AppCompatActivity() {
    @Inject lateinit var lockManager: LockManager
    @Inject lateinit var settingsRepository: SettingsRepository
    private val pendingAction = MutableStateFlow<LaunchAction?>(null)

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        // Ekran döndürülünce aynı kısayol ikinci kez çalışmasın.
        if (savedInstanceState == null) pendingAction.value = LaunchAction.from(intent)
        setContent {
            val settings by settingsRepository.settings.collectAsStateWithLifecycle(initialValue = null)
            val lockState by lockManager.state.collectAsStateWithLifecycle()
            val action by pendingAction.collectAsStateWithLifecycle()
            NotDefteriTheme((settings ?: AppSettings()).theme) {
                val colors = LocalAppColors.current
                LaunchedEffect(colors.isDark) {
                    WindowCompat.getInsetsController(window, window.decorView).apply {
                        isAppearanceLightStatusBars = !colors.isDark
                        isAppearanceLightNavigationBars = !colors.isDark
                    }
                }
                LaunchedEffect(settings?.isLockEnabled) { settings?.let { setSecure(it.isLockEnabled) } }
                Box(Modifier.fillMaxSize().background(colors.canvas)) {
                    if (lockState != LockState.UNKNOWN && settings != null) {
                        AppNavigation(
                            // Kilitliyken gelen kısayol ya da paylaşım, kilit açılana kadar bekler.
                            launchAction = action.takeIf { lockState == LockState.UNLOCKED },
                            isLocked = lockState == LockState.LOCKED,
                            onLaunchActionHandled = { pendingAction.value = null },
                        )
                        if (lockState == LockState.LOCKED) PinGate(onUnlocked = lockManager::unlock)
                    }
                }
            }
        }
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        pendingAction.value = LaunchAction.from(intent)
    }

    /** Kilit açıkken ekran görüntüsü ve son uygulamalar önizlemesi engellenir. */
    private fun setSecure(isSecure: Boolean) {
        if (isSecure) window.addFlags(WindowManager.LayoutParams.FLAG_SECURE)
        else window.clearFlags(WindowManager.LayoutParams.FLAG_SECURE)
    }
}
