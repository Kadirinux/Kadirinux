package com.kadirinux.notdefteri.ui.components

import android.Manifest
import android.content.Context
import android.content.pm.PackageManager
import android.os.Build
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.WindowInsetsSides
import androidx.compose.foundation.layout.only
import androidx.compose.foundation.layout.safeDrawing
import androidx.compose.foundation.layout.windowInsetsPadding
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.core.content.ContextCompat
import java.text.DateFormat
import java.time.Instant
import java.time.LocalDate
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.time.format.FormatStyle
import java.util.Date
import java.util.Locale

@Composable
fun Modifier.safeTopPadding(): Modifier =
    windowInsetsPadding(WindowInsets.safeDrawing.only(WindowInsetsSides.Top + WindowInsetsSides.Horizontal))

@Composable
fun Modifier.safeBottomPadding(): Modifier =
    windowInsetsPadding(WindowInsets.safeDrawing.only(WindowInsetsSides.Bottom + WindowInsetsSides.Horizontal))

fun Context.hasPermission(permission: String): Boolean =
    ContextCompat.checkSelfPermission(this, permission) == PackageManager.PERMISSION_GRANTED

/**
 * İzni yalnızca özelliğe basıldığı anda ister ve sonucu bildirir.
 * İzinlerden en az biri verilmişse (ör. yaklaşık konum) başarılı sayılır.
 */
@Composable
fun rememberPermissionRequest(vararg permissions: String, onResult: (Boolean) -> Unit): () -> Unit {
    val context = LocalContext.current
    val currentOnResult by rememberUpdatedState(onResult)
    val launcher = rememberLauncherForActivityResult(ActivityResultContracts.RequestMultiplePermissions()) { results ->
        currentOnResult(results.values.any { it })
    }
    return {
        if (permissions.any(context::hasPermission)) currentOnResult(true) else launcher.launch(arrayOf(*permissions))
    }
}

/** Hatırlatıcı kurulurken bildirim iznini ister; reddedilse de hatırlatıcı listede görünür. */
@Composable
fun rememberNotificationPermissionRequest(onReady: () -> Unit): () -> Unit {
    val currentOnReady by rememberUpdatedState(onReady)
    if (Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU) return { currentOnReady() }
    return rememberPermissionRequest(Manifest.permission.POST_NOTIFICATIONS) { currentOnReady() }
}

/** Dialog'larda metin durumunu kısaca tutmak için. */
@Composable
fun rememberText(initial: String = ""): TextHolder = remember { TextHolder(initial) }

class TextHolder(initial: String) {
    var value by mutableStateOf(initial)
}

fun formatDuration(milliseconds: Long): String {
    val seconds = milliseconds / 1000
    val hours = seconds / 3600
    return if (hours > 0) "%d:%02d:%02d".format(Locale.ROOT, hours, seconds / 60 % 60, seconds % 60)
    else "%d:%02d".format(Locale.ROOT, seconds / 60, seconds % 60)
}

/** Bugünse yalnızca saat, değilse kısa tarih. */
fun formatShortDate(millis: Long): String {
    val isToday = Instant.ofEpochMilli(millis).atZone(ZoneId.systemDefault()).toLocalDate() == LocalDate.now()
    val format = if (isToday) DateFormat.getTimeInstance(DateFormat.SHORT) else DateFormat.getDateInstance(DateFormat.MEDIUM)
    return format.format(Date(millis))
}

fun formatDateTime(millis: Long): String =
    DateTimeFormatter.ofLocalizedDateTime(FormatStyle.FULL, FormatStyle.SHORT)
        .format(Instant.ofEpochMilli(millis).atZone(ZoneId.systemDefault()))
