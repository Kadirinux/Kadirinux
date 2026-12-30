package com.kadirinux.notdefteri.ui.reminders

import android.content.Intent
import android.net.Uri
import android.os.Build
import android.provider.Settings
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Alarm
import androidx.compose.material.icons.rounded.Check
import androidx.compose.material.icons.rounded.Delete
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.core.app.NotificationManagerCompat
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.LifecycleEventEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.domain.model.Reminder
import com.kadirinux.notdefteri.domain.repository.ReminderRepository
import com.kadirinux.notdefteri.reminder.SystemAlarmScheduler
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.EmptyState
import com.kadirinux.notdefteri.ui.components.formatDateTime
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import javax.inject.Inject

@HiltViewModel
class RemindersViewModel @Inject constructor(
    private val repository: ReminderRepository,
    private val alarms: SystemAlarmScheduler,
) : ViewModel() {
    val reminders = repository.observePending().stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), null)

    fun canScheduleExact(): Boolean = alarms.canScheduleExact()
    fun complete(id: Long) = viewModelScope.launch { repository.complete(id) }
    fun delete(id: Long) = viewModelScope.launch { repository.delete(id) }

    /** Kesin alarm izni yeni verildiyse bekleyenler kesin saate taşınır. */
    fun reschedule() = viewModelScope.launch { repository.rescheduleAll() }
}

@Composable
fun RemindersScreen(onBack: () -> Unit, onOpenNote: (Long) -> Unit, viewModel: RemindersViewModel = hiltViewModel()) {
    val reminders by viewModel.reminders.collectAsStateWithLifecycle()
    val context = LocalContext.current
    var canNotify by remember { mutableStateOf(true) }
    var isExact by remember { mutableStateOf(true) }
    LifecycleEventEffect(Lifecycle.Event.ON_RESUME) {
        canNotify = NotificationManagerCompat.from(context).areNotificationsEnabled()
        val nowExact = viewModel.canScheduleExact()
        if (nowExact && !isExact) viewModel.reschedule()
        isExact = nowExact
    }

    AppScreen(stringResource(R.string.reminders), onBack = onBack) { padding ->
        val list = reminders ?: return@AppScreen
        LazyColumn(
            Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(Dimens.screenPadding),
            verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
        ) {
            if (!canNotify) item(key = "notify") {
                PermissionCard(stringResource(R.string.notifications_off)) {
                    context.startActivity(
                        Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Settings.EXTRA_APP_PACKAGE, context.packageName),
                    )
                }
            }
            if (!isExact && Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) item(key = "exact") {
                PermissionCard(stringResource(R.string.exact_alarm_off)) {
                    context.startActivity(
                        Intent(Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM, Uri.fromParts("package", context.packageName, null)),
                    )
                }
            }
            if (list.isEmpty()) item(key = "empty") {
                EmptyState(
                    Icons.Rounded.Alarm, stringResource(R.string.no_reminders), stringResource(R.string.no_reminders_hint),
                    LocalAppColors.current.gold, Modifier.fillParentMaxSize(0.8f),
                )
            }
            items(list, key = { it.id }) { reminder ->
                ReminderCard(
                    reminder, Modifier.animateItem(), onOpen = reminder.noteId?.let { id -> { onOpenNote(id) } },
                    onComplete = { viewModel.complete(reminder.id) }, onDelete = { viewModel.delete(reminder.id) },
                )
            }
        }
    }
}

@Composable
private fun PermissionCard(text: String, onOpenSettings: () -> Unit) {
    val colors = LocalAppColors.current
    ChunkySurface(Modifier.fillMaxWidth(), tone = colors.orange.copy(face = colors.orange.tint), border = colors.orange.face) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
            Text(text, style = MaterialTheme.typography.titleSmall, color = colors.ink)
            ChunkyButton(stringResource(R.string.open_settings), onOpenSettings, tone = colors.orange)
        }
    }
}

@Composable
private fun ReminderCard(reminder: Reminder, modifier: Modifier, onOpen: (() -> Unit)?, onComplete: () -> Unit, onDelete: () -> Unit) {
    val colors = LocalAppColors.current
    val isOverdue = reminder.at < System.currentTimeMillis()
    ChunkySurface(modifier.fillMaxWidth(), border = if (isOverdue) colors.orange.face else colors.border, onClick = onOpen) {
        Row(
            Modifier.padding(14.dp), horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            ChunkyIconButton(Icons.Rounded.Check, stringResource(R.string.reminder_mark_done), onComplete, tone = colors.green)
            Column(Modifier.weight(1f)) {
                Text(reminder.title, style = MaterialTheme.typography.titleMedium)
                Text(formatDateTime(reminder.at), style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
                if (isOverdue) Text(stringResource(R.string.overdue), style = MaterialTheme.typography.labelMedium)
            }
            ChunkyIconButton(Icons.Rounded.Delete, stringResource(R.string.delete), onDelete)
        }
    }
}
