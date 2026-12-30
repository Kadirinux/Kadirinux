package com.kadirinux.notdefteri.ui.settings

import android.Manifest
import android.content.Intent
import android.net.Uri
import android.provider.Settings
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.CheckCircle
import androidx.compose.material.icons.rounded.RemoveCircleOutline
import androidx.compose.material.icons.rounded.WifiOff
import androidx.compose.material3.Icon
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
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LifecycleEventEffect
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyButton
import com.kadirinux.notdefteri.ui.components.ChunkySurface
import com.kadirinux.notdefteri.ui.components.hasPermission
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors

private val DATA_ROWS = listOf(
    R.string.data_notes to R.string.data_notes_where,
    R.string.data_files to R.string.data_files_where,
    R.string.data_locked to R.string.data_locked_where,
    R.string.data_speech to R.string.data_speech_where,
    R.string.data_analysis to R.string.data_analysis_where,
    R.string.data_location to R.string.data_location_where,
    R.string.data_calendar to R.string.data_calendar_where,
    R.string.data_export to R.string.data_export_where,
    R.string.data_system_backup to R.string.data_system_backup_where,
)

/** Hangi verinin nerede işlendiğini ve izinlerin gerçek, anlık durumunu gösterir. */
@Composable
fun PrivacyScreen(onBack: () -> Unit) {
    val context = LocalContext.current
    val colors = LocalAppColors.current
    var permissions by remember { mutableStateOf<List<Triple<Int, Int, Boolean>>>(emptyList()) }
    // Kullanıcı sistem ayarlarından dönünce durum tazelensin.
    LifecycleEventEffect(Lifecycle.Event.ON_RESUME) {
        val canNotify = NotificationManagerCompat.from(context).areNotificationsEnabled()
        val hasLocation = context.hasPermission(Manifest.permission.ACCESS_COARSE_LOCATION)
        permissions = listOf(
            Triple(R.string.permission_microphone, R.string.permission_microphone_why, context.hasPermission(Manifest.permission.RECORD_AUDIO)),
            Triple(R.string.permission_notifications, R.string.permission_notifications_why, canNotify),
            Triple(R.string.permission_calendar, R.string.permission_calendar_why, context.hasPermission(Manifest.permission.WRITE_CALENDAR)),
            Triple(R.string.permission_location, R.string.permission_location_why, hasLocation),
        )
    }

    AppScreen(stringResource(R.string.privacy_panel), onBack = onBack) { padding ->
        Column(
            Modifier.fillMaxSize().padding(padding).verticalScroll(rememberScrollState()).padding(Dimens.screenPadding),
            verticalArrangement = Arrangement.spacedBy(Dimens.gapLarge),
        ) {
            ChunkySurface(Modifier.fillMaxWidth(), tone = colors.green.copy(face = colors.green.tint), border = colors.green.face) {
                Row(Modifier.padding(16.dp), horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge)) {
                    Icon(Icons.Rounded.WifiOff, contentDescription = null, tint = colors.ink)
                    Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Text(stringResource(R.string.privacy_headline), style = MaterialTheme.typography.titleMedium, color = colors.ink)
                        Text(stringResource(R.string.privacy_no_internet), style = MaterialTheme.typography.bodyMedium, color = colors.ink)
                    }
                }
            }
            Text(stringResource(R.string.where_is_data), style = MaterialTheme.typography.titleLarge)
            DATA_ROWS.forEach { (title, place) -> InfoCard(stringResource(title), stringResource(place)) }

            Text(stringResource(R.string.permissions), style = MaterialTheme.typography.titleLarge)
            permissions.forEach { (name, reason, isGranted) -> PermissionCard(stringResource(name), stringResource(reason), isGranted) }
            InfoCard(stringResource(R.string.permission_camera), stringResource(R.string.permission_camera_why))
            ChunkyButton(stringResource(R.string.manage_permissions), {
                context.startActivity(
                    Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS, Uri.fromParts("package", context.packageName, null)),
                )
            }, Modifier.fillMaxWidth(), tone = colors.blue)
        }
    }
}

@Composable
private fun InfoCard(title: String, text: String) = ChunkySurface(Modifier.fillMaxWidth()) {
    Column(Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
        Text(title, style = MaterialTheme.typography.titleSmall)
        Text(text, style = MaterialTheme.typography.bodySmall, color = LocalAppColors.current.inkSoft)
    }
}

@Composable
private fun PermissionCard(title: String, reason: String, isGranted: Boolean) = ChunkySurface(Modifier.fillMaxWidth()) {
    val colors = LocalAppColors.current
    Row(
        Modifier.padding(14.dp), horizontalArrangement = Arrangement.spacedBy(Dimens.gapLarge), verticalAlignment = Alignment.CenterVertically,
    ) {
        Column(Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Text(title, style = MaterialTheme.typography.titleSmall)
            Text(reason, style = MaterialTheme.typography.bodySmall, color = colors.inkSoft)
        }
        Column(horizontalAlignment = Alignment.CenterHorizontally) {
            Icon(
                if (isGranted) Icons.Rounded.CheckCircle else Icons.Rounded.RemoveCircleOutline,
                contentDescription = null, tint = if (isGranted) colors.green.lip else colors.inkSoft,
            )
            Text(stringResource(if (isGranted) R.string.granted else R.string.not_granted), style = MaterialTheme.typography.labelSmall)
        }
    }
}
