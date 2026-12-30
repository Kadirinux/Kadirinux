package com.kadirinux.notdefteri.ui.settings

import android.net.Uri
import android.util.Log
import androidx.activity.compose.LocalActivity
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AppCompatDelegate
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.selection.toggleable
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Lock
import androidx.compose.material.icons.rounded.PrivacyTip
import androidx.compose.material.icons.rounded.Restore
import androidx.compose.material.icons.rounded.Save
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Switch
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalResources
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import androidx.core.os.LocaleListCompat
import androidx.fragment.app.FragmentActivity
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.kadirinux.notdefteri.BuildConfig
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.security.BackupCrypto
import com.kadirinux.notdefteri.core.security.PinHash
import com.kadirinux.notdefteri.core.security.PinPolicy
import com.kadirinux.notdefteri.data.security.LockManager
import com.kadirinux.notdefteri.data.security.PinResult
import com.kadirinux.notdefteri.data.settings.AppSettings
import com.kadirinux.notdefteri.data.settings.SettingsRepository
import com.kadirinux.notdefteri.data.settings.SpeechLanguage
import com.kadirinux.notdefteri.data.settings.ThemeMode
import com.kadirinux.notdefteri.domain.repository.NoteRepository
import com.kadirinux.notdefteri.export.BackupManager
import com.kadirinux.notdefteri.speech.SpeechModels
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyChip
import com.kadirinux.notdefteri.ui.components.ChunkyDialog
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.ChunkyTextField
import com.kadirinux.notdefteri.ui.components.rememberText
import com.kadirinux.notdefteri.ui.lock.canUseBiometrics
import com.kadirinux.notdefteri.ui.recorder.LanguageChips
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.receiveAsFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import kotlinx.serialization.SerializationException
import java.io.IOException
import java.time.LocalDate
import javax.crypto.AEADBadTagException
import javax.inject.Inject

@HiltViewModel
class SettingsViewModel @Inject constructor(
    private val repository: SettingsRepository,
    private val lockManager: LockManager,
    private val backups: BackupManager,
    private val notes: NoteRepository,
) : ViewModel() {
    val settings = repository.settings.stateIn(viewModelScope, SharingStarted.Eagerly, null)
    var isBusy by mutableStateOf(false)
        private set

    sealed interface Message {
        data class BackedUp(val count: Int) : Message
        data class Restored(val count: Int) : Message
        data object WrongPassword : Message
        data object Failed : Message
    }

    private val messageChannel = Channel<Message>(Channel.BUFFERED)
    val messages = messageChannel.receiveAsFlow()

    fun setTheme(theme: ThemeMode) = viewModelScope.launch { repository.setTheme(theme) }
    fun setLockAfter(milliseconds: Long) = viewModelScope.launch { repository.setLockAfter(milliseconds) }
    fun setBiometric(isEnabled: Boolean) = viewModelScope.launch { repository.setBiometricEnabled(isEnabled) }
    fun setSuggestions(isEnabled: Boolean) = viewModelScope.launch { repository.setSuggestionsEnabled(isEnabled) }
    fun setSpeechLanguage(language: SpeechLanguage) = viewModelScope.launch { repository.setSpeechLanguage(language) }
    fun setNoiseSuppression(isEnabled: Boolean) = viewModelScope.launch { repository.setNoiseSuppressionEnabled(isEnabled) }

    suspend fun verifyPin(pin: String): Boolean = lockManager.verifyPin(pin) == PinResult.Correct

    fun setPin(pin: String?) = viewModelScope.launch {
        // PIN'siz kilit bir şeyi korumaz; kullanıcıya söylendiği gibi kilitli notlar normale döner.
        if (pin == null) notes.unlockAll()
        repository.setPin(pin?.let { withContext(Dispatchers.Default) { PinHash.create(it) } })
    }

    fun backup(target: Uri, password: String) = perform { Message.BackedUp(backups.backup(target, password)) }

    fun restore(source: Uri, password: String) = perform { Message.Restored(backups.restore(source, password)) }

    private fun perform(block: suspend () -> Message) {
        if (isBusy) return
        isBusy = true
        viewModelScope.launch {
            val message = try {
                block()
            } catch (_: AEADBadTagException) {
                Message.WrongPassword
            } catch (error: IOException) {
                // Şifre çözücü akış, yanlış parolayı IOException içine sarabilir.
                if (error.cause is AEADBadTagException) Message.WrongPassword else failed(error)
            } catch (error: SerializationException) {
                failed(error)
            }
            isBusy = false
            messageChannel.send(message)
        }
    }

    private fun failed(error: Exception): Message {
        Log.w("SettingsViewModel", "Yedek işlemi başarısız", error)
        return Message.Failed
    }
}

private enum class SettingsDialog { SetPin, RemovePin, Backup, Restore }

@Composable
fun SettingsScreen(onBack: () -> Unit, onPrivacy: () -> Unit, viewModel: SettingsViewModel = hiltViewModel()) {
    val settings by viewModel.settings.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    val resources = LocalResources.current
    var dialog by remember { mutableStateOf<SettingsDialog?>(null) }

    LaunchedEffect(viewModel) {
        viewModel.messages.collect { message ->
            snackbar.showSnackbar(
                when (message) {
                    is SettingsViewModel.Message.BackedUp -> resources.getString(R.string.backup_done, message.count)
                    is SettingsViewModel.Message.Restored -> resources.getString(R.string.restore_done, message.count)
                    SettingsViewModel.Message.WrongPassword -> resources.getString(R.string.wrong_password)
                    SettingsViewModel.Message.Failed -> resources.getString(R.string.backup_failed)
                },
            )
        }
    }

    AppScreen(stringResource(R.string.settings), onBack = onBack, snackbar = snackbar) { padding ->
        val current = settings ?: return@AppScreen
        Column(
            Modifier.fillMaxSize().padding(padding).verticalScroll(rememberScrollState()).padding(Dimens.screenPadding),
            verticalArrangement = Arrangement.spacedBy(Dimens.screenPadding),
        ) {
            ChunkyButton(
                stringResource(R.string.privacy_panel), onPrivacy, Modifier.fillMaxWidth(),
                tone = LocalAppColors.current.green, icon = Icons.Rounded.PrivacyTip,
            )
            AppearanceSection(current, viewModel)
            SecuritySection(current, viewModel, onDialog = { dialog = it })
            AiSection(current, viewModel)
            BackupSection(viewModel.isBusy, onDialog = { dialog = it })
            Text(stringResource(R.string.version, BuildConfig.VERSION_NAME), style = MaterialTheme.typography.bodySmall)
        }
    }
    PinDialogs(dialog, settings, viewModel, onDismiss = { dialog = null })
    BackupDialogs(dialog, viewModel, onDismiss = { dialog = null })
}

@Composable
private fun Section(title: String, content: @Composable ColumnScope.() -> Unit) {
    ChunkySurface(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            Text(title, style = MaterialTheme.typography.titleMedium)
            content()
        }
    }
}

@Composable
private fun Chips(content: @Composable () -> Unit) =
    FlowRow(horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalArrangement = Arrangement.spacedBy(Dimens.gap)) { content() }

@Composable
private fun SwitchRow(title: String, description: String, isChecked: Boolean, onChange: (Boolean) -> Unit) {
    Row(
        Modifier.fillMaxWidth().toggleable(isChecked, role = Role.Switch, onValueChange = onChange),
        horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge), verticalAlignment = Alignment.CenterVertically,
    ) {
        Column(Modifier.weight(1f)) {
            Text(title, style = MaterialTheme.typography.titleSmall)
            Text(description, style = MaterialTheme.typography.bodySmall, color = LocalAppColors.current.inkSoft)
        }
        Switch(isChecked, onCheckedChange = null)
    }
}

@Composable
private fun AppearanceSection(settings: AppSettings, viewModel: SettingsViewModel) = Section(stringResource(R.string.appearance)) {
    Chips {
        ChunkyChip(stringResource(R.string.theme_system), settings.theme == ThemeMode.SYSTEM, { viewModel.setTheme(ThemeMode.SYSTEM) })
        ChunkyChip(stringResource(R.string.theme_light), settings.theme == ThemeMode.LIGHT, { viewModel.setTheme(ThemeMode.LIGHT) })
        ChunkyChip(stringResource(R.string.theme_dark), settings.theme == ThemeMode.DARK, { viewModel.setTheme(ThemeMode.DARK) })
    }
    Text(stringResource(R.string.app_language), style = MaterialTheme.typography.titleSmall)
    val language = AppCompatDelegate.getApplicationLocales().toLanguageTags()
    Chips {
        for ((tag, label) in listOf("" to stringResource(R.string.theme_system), "tr" to "Türkçe", "en" to "English")) {
            ChunkyChip(label, language == tag, { AppCompatDelegate.setApplicationLocales(LocaleListCompat.forLanguageTags(tag)) })
        }
    }
}

@Composable
private fun SecuritySection(settings: AppSettings, viewModel: SettingsViewModel, onDialog: (SettingsDialog) -> Unit) =
    Section(stringResource(R.string.security)) {
        val colors = LocalAppColors.current
        Text(stringResource(R.string.lock_description), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
        if (!settings.isLockEnabled) {
            ChunkyButton(stringResource(R.string.set_pin), { onDialog(SettingsDialog.SetPin) }, icon = Icons.Rounded.Lock)
            return@Section
        }
        val activity = LocalActivity.current as? FragmentActivity
        if (activity?.canUseBiometrics() == true) {
            SwitchRow(
                stringResource(R.string.biometric), stringResource(R.string.biometric_description),
                settings.isBiometricEnabled, onChange = { viewModel.setBiometric(it) },
            )
        }
        Text(stringResource(R.string.lock_after), style = MaterialTheme.typography.titleSmall)
        Chips {
            for ((delay, label) in listOf(0L to R.string.immediately, 60_000L to R.string.one_minute, 300_000L to R.string.five_minutes)) {
                ChunkyChip(stringResource(label), settings.lockAfterMs == delay, { viewModel.setLockAfter(delay) })
            }
        }
        Chips {
            ChunkyButton(stringResource(R.string.change_pin), { onDialog(SettingsDialog.SetPin) }, tone = colors.neutral)
            ChunkyButton(stringResource(R.string.remove_pin), { onDialog(SettingsDialog.RemovePin) }, tone = colors.red)
        }
    }

@Composable
private fun AiSection(settings: AppSettings, viewModel: SettingsViewModel) = Section(stringResource(R.string.ai_section)) {
    SwitchRow(
        stringResource(R.string.suggestions), stringResource(R.string.suggestions_description),
        settings.areSuggestionsEnabled, onChange = { viewModel.setSuggestions(it) },
    )
    Text(stringResource(R.string.speech_language), style = MaterialTheme.typography.titleSmall)
    LanguageChips(settings.speechLanguage ?: SpeechModels.defaultLanguage()) { viewModel.setSpeechLanguage(it) }
    SwitchRow(
        stringResource(R.string.noise_suppression), stringResource(R.string.noise_suppression_description),
        settings.isNoiseSuppressionEnabled, onChange = { viewModel.setNoiseSuppression(it) },
    )
}

@Composable
private fun BackupSection(isBusy: Boolean, onDialog: (SettingsDialog) -> Unit) = Section(stringResource(R.string.backup)) {
    Text(stringResource(R.string.backup_description), style = MaterialTheme.typography.bodySmall, color = LocalAppColors.current.inkSoft)
    if (isBusy) CircularProgressIndicator()
    Chips {
        ChunkyButton(stringResource(R.string.back_up), { onDialog(SettingsDialog.Backup) }, icon = Icons.Rounded.Save, enabled = !isBusy)
        ChunkyButton(
            stringResource(R.string.restore), { onDialog(SettingsDialog.Restore) },
            tone = LocalAppColors.current.blue, icon = Icons.Rounded.Restore, enabled = !isBusy,
        )
    }
}

@Composable
private fun PinField(value: String, onChange: (String) -> Unit, placeholder: String) = ChunkyTextField(
    value, { text -> onChange(text.filter { it in '0'..'9' }.take(PinPolicy.MAX_LENGTH)) }, placeholder,
    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.NumberPassword),
    visualTransformation = PasswordVisualTransformation(),
)

/** PIN değiştirmek ya da kaldırmak mevcut PIN'i ister; açık bırakılan telefonda kilit kapatılamaz. */
@Composable
private fun PinDialogs(dialog: SettingsDialog?, settings: AppSettings?, viewModel: SettingsViewModel, onDismiss: () -> Unit) {
    if (dialog != SettingsDialog.SetPin && dialog != SettingsDialog.RemovePin) return
    val hasPin = settings?.isLockEnabled == true
    val isRemoving = dialog == SettingsDialog.RemovePin
    val oldPin = rememberText()
    val newPin = rememberText()
    val repeated = rememberText()
    var isWrong by remember { mutableStateOf(false) }
    var isChecking by remember { mutableStateOf(false) }
    val isNewPinValid = isRemoving || (PinPolicy.isValid(newPin.value) && newPin.value == repeated.value)

    LaunchedEffect(isChecking) {
        if (!isChecking) return@LaunchedEffect
        if (!hasPin || viewModel.verifyPin(oldPin.value)) {
            viewModel.setPin(if (isRemoving) null else newPin.value)
            onDismiss()
        } else {
            isWrong = true
            isChecking = false
        }
    }

    ChunkyDialog(
        stringResource(if (isRemoving) R.string.remove_pin else R.string.set_pin), onDismiss,
        stringResource(if (isRemoving) R.string.remove_pin else R.string.save), { isWrong = false; isChecking = true },
        confirmTone = if (isRemoving) LocalAppColors.current.red else LocalAppColors.current.green,
        isConfirmEnabled = !isChecking && isNewPinValid && (!hasPin || PinPolicy.isValid(oldPin.value)),
    ) {
        if (hasPin) PinField(oldPin.value, { oldPin.value = it }, stringResource(R.string.current_pin))
        if (!isRemoving) {
            PinField(newPin.value, { newPin.value = it }, stringResource(R.string.new_pin))
            PinField(repeated.value, { repeated.value = it }, stringResource(R.string.repeat_pin))
            Text(stringResource(R.string.pin_warning), style = MaterialTheme.typography.bodySmall)
        } else {
            Text(stringResource(R.string.remove_pin_warning), style = MaterialTheme.typography.bodySmall)
        }
        if (isWrong) Text(stringResource(R.string.pin_wrong), style = MaterialTheme.typography.titleSmall)
    }
}

@Composable
private fun BackupDialogs(dialog: SettingsDialog?, viewModel: SettingsViewModel, onDismiss: () -> Unit) {
    val password = rememberText()
    val repeated = rememberText()
    fun finish() {
        password.value = ""
        repeated.value = ""
    }
    val create = rememberLauncherForActivityResult(ActivityResultContracts.CreateDocument("application/octet-stream")) { uri ->
        uri?.let { viewModel.backup(it, password.value) }
        finish()
    }
    val open = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
        uri?.let { viewModel.restore(it, password.value) }
        finish()
    }
    if (dialog != SettingsDialog.Backup && dialog != SettingsDialog.Restore) return
    val isBackup = dialog == SettingsDialog.Backup
    val isLongEnough = password.value.length >= BackupCrypto.MIN_PASSWORD_LENGTH
    ChunkyDialog(
        stringResource(if (isBackup) R.string.back_up else R.string.restore), { finish(); onDismiss() }, stringResource(R.string.choose_file),
        {
            onDismiss()
            if (isBackup) create.launch("not-defteri-${LocalDate.now()}.ndb") else open.launch(arrayOf("*/*"))
        },
        isConfirmEnabled = isLongEnough && (!isBackup || password.value == repeated.value),
    ) {
        Text(
            stringResource(if (isBackup) R.string.backup_password_hint else R.string.restore_hint),
            style = MaterialTheme.typography.bodySmall,
        )
        PasswordField(password.value, { password.value = it }, stringResource(R.string.password))
        if (isBackup) PasswordField(repeated.value, { repeated.value = it }, stringResource(R.string.repeat_password))
    }
}

@Composable
private fun PasswordField(value: String, onChange: (String) -> Unit, placeholder: String) = ChunkyTextField(
    value, onChange, placeholder,
    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
    visualTransformation = PasswordVisualTransformation(),
)
