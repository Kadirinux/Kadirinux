package com.kadirinux.notdefteri.ui.lock

import androidx.activity.compose.BackHandler
import androidx.biometric.BiometricManager
import androidx.biometric.BiometricManager.Authenticators.BIOMETRIC_WEAK
import androidx.biometric.BiometricPrompt
import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.keyframes
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.Backspace
import androidx.compose.material.icons.rounded.Check
import androidx.compose.material.icons.rounded.Fingerprint
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.core.content.ContextCompat
import androidx.fragment.app.FragmentActivity
import androidx.activity.compose.LocalActivity
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.security.PinPolicy
import com.kadirinux.notdefteri.data.security.LockManager
import com.kadirinux.notdefteri.data.security.PinResult
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.formatDuration
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import javax.inject.Inject

@HiltViewModel
class PinGateViewModel @Inject constructor(private val lockManager: LockManager, settings: SettingsRepository) : ViewModel() {
    val isBiometricEnabled = settings.settings.map { it.isBiometricEnabled }
        .stateIn(viewModelScope, SharingStarted.Eagerly, null)

    suspend fun verify(pin: String): PinResult = lockManager.verifyPin(pin)
}

/** Hem uygulama kilidi hem kilitli not için kullanılan doğrulama ekranı. */
@Composable
fun PinGate(onUnlocked: () -> Unit, onCancel: (() -> Unit)? = null, viewModel: PinGateViewModel = hiltViewModel()) {
    val colors = LocalAppColors.current
    val activity = LocalActivity.current
    val haptics = LocalHapticFeedback.current
    val scope = rememberCoroutineScope()
    val shake = remember { Animatable(0f) }
    val isBiometricEnabled by viewModel.isBiometricEnabled.collectAsStateWithLifecycle()
    var pin by remember { mutableStateOf("") }
    var error by remember { mutableStateOf<PinResult?>(null) }
    var isChecking by remember { mutableStateOf(false) }
    var biometricRequest by remember { mutableIntStateOf(0) }
    val biometricTitle = stringResource(R.string.unlock_title)
    val usePin = stringResource(R.string.use_pin)

    BackHandler { if (onCancel != null) onCancel() else activity?.moveTaskToBack(true) }

    LaunchedEffect(isBiometricEnabled, biometricRequest) {
        if (isBiometricEnabled == true) (activity as? FragmentActivity)?.promptBiometric(biometricTitle, usePin, onUnlocked)
    }

    fun submit() {
        if (isChecking || !PinPolicy.isValid(pin)) return
        isChecking = true
        scope.launch {
            val result = viewModel.verify(pin)
            isChecking = false
            pin = ""
            if (result == PinResult.Correct) {
                onUnlocked()
            } else {
                error = result
                haptics.performHapticFeedback(HapticFeedbackType.LongPress)
                shake.animateTo(0f, keyframes {
                    durationMillis = 300
                    -18f at 50
                    18f at 120
                    -12f at 190
                    8f at 250
                })
            }
        }
    }

    Column(
        Modifier
            .fillMaxSize()
            .background(colors.canvas)
            // Alttaki ekrana dokunuş geçmesin.
            .pointerInput(Unit) { awaitPointerEventScope { while (true) awaitPointerEvent() } }
            .safeDrawingPadding()
            .verticalScroll(rememberScrollState())
            .padding(24.dp)
            .testTag("pin_gate"),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(20.dp, Alignment.CenterVertically),
    ) {
        Text(stringResource(R.string.unlock_title), style = MaterialTheme.typography.headlineMedium)
        PinDots(pin.length, Modifier.graphicsLayer { translationX = shake.value * density })
        val message = when (val current = error) {
            is PinResult.Blocked -> stringResource(R.string.pin_blocked, formatDuration(current.remainingMs))
            PinResult.Wrong -> stringResource(R.string.pin_wrong)
            else -> stringResource(R.string.pin_hint)
        }
        Text(message, style = MaterialTheme.typography.titleSmall, color = colors.ink, textAlign = TextAlign.Center)
        PinPad(
            onDigit = { if (pin.length < PinPolicy.MAX_LENGTH) { pin += it; error = null } },
            onDelete = { pin = pin.dropLast(1) },
            onSubmit = ::submit,
            canSubmit = PinPolicy.isValid(pin) && !isChecking,
        )
        Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            if (isBiometricEnabled == true) {
                ChunkyIconButton(
                    Icons.Rounded.Fingerprint, stringResource(R.string.use_biometric), { biometricRequest++ },
                    size = 56.dp, tone = colors.blue,
                )
            }
            if (onCancel != null) {
                ChunkyButton(stringResource(R.string.cancel), onCancel, tone = colors.neutral)
            }
        }
    }
}

@Composable
fun PinDots(length: Int, modifier: Modifier = Modifier) {
    val colors = LocalAppColors.current
    val description = stringResource(R.string.pin_digits_entered, length)
    Row(modifier.semantics { contentDescription = description }, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
        repeat(maxOf(PinPolicy.MIN_LENGTH, length)) { index ->
            val isFilled = index < length
            Box(
                Modifier.size(20.dp)
                    .background(if (isFilled) colors.green.face else colors.sunken, CircleShape)
                    .border(Dimens.border, if (isFilled) colors.green.lip else colors.border, CircleShape),
            )
        }
    }
}

@Composable
fun PinPad(onDigit: (Char) -> Unit, onDelete: () -> Unit, onSubmit: () -> Unit, canSubmit: Boolean) {
    val colors = LocalAppColors.current
    Column(verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
        for (row in listOf("123", "456", "789")) {
            Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) { row.forEach { DigitKey(it, onDigit) } }
        }
        Row(horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            ChunkyIconButton(Icons.AutoMirrored.Rounded.Backspace, stringResource(R.string.delete_digit), onDelete, size = 68.dp)
            DigitKey('0', onDigit)
            ChunkyIconButton(Icons.Rounded.Check, stringResource(R.string.confirm), onSubmit, size = 68.dp, tone = colors.green, enabled = canSubmit)
        }
    }
}

@Composable
private fun DigitKey(digit: Char, onDigit: (Char) -> Unit) {
    ChunkySurface(Modifier.size(width = 68.dp, height = 72.dp), onClick = { onDigit(digit) }, contentAlignment = Alignment.Center) {
        Text(digit.toString(), style = MaterialTheme.typography.headlineSmall, color = LocalAppColors.current.ink)
    }
}

fun FragmentActivity.canUseBiometrics(): Boolean =
    BiometricManager.from(this).canAuthenticate(BIOMETRIC_WEAK) == BiometricManager.BIOMETRIC_SUCCESS

private fun FragmentActivity.promptBiometric(title: String, negativeText: String, onSuccess: () -> Unit) {
    if (!canUseBiometrics()) return
    val callback = object : BiometricPrompt.AuthenticationCallback() {
        override fun onAuthenticationSucceeded(result: BiometricPrompt.AuthenticationResult) = onSuccess()
    }
    val info = BiometricPrompt.PromptInfo.Builder().setTitle(title).setNegativeButtonText(negativeText)
        .setAllowedAuthenticators(BIOMETRIC_WEAK).build()
    BiometricPrompt(this, ContextCompat.getMainExecutor(this), callback).authenticate(info)
}
