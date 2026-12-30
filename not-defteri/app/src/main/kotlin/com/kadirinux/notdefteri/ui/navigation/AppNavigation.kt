package com.kadirinux.notdefteri.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.Modifier
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.dropUnlessResumed
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import com.kadirinux.notdefteri.LaunchAction
import com.kadirinux.notdefteri.ui.command.CommandScreen
import com.kadirinux.notdefteri.ui.drawing.DrawingScreen
import com.kadirinux.notdefteri.ui.editor.EditorScreen
import com.kadirinux.notdefteri.ui.home.HomeScreen
import com.kadirinux.notdefteri.ui.recorder.RecorderScreen
import com.kadirinux.notdefteri.ui.recorder.TranscriptScreen
import com.kadirinux.notdefteri.ui.reminders.RemindersScreen
import com.kadirinux.notdefteri.ui.settings.PrivacyScreen
import com.kadirinux.notdefteri.ui.settings.SettingsScreen
import com.kadirinux.notdefteri.ui.trash.TrashScreen
import kotlinx.serialization.Serializable

@Serializable data class HomeRoute(val query: String = "")
@Serializable data class EditorRoute(val noteId: Long)
@Serializable data class RecorderRoute(val noteId: Long)
@Serializable data class TranscriptRoute(val attachmentId: Long)
@Serializable data class DrawingRoute(val noteId: Long)
@Serializable data class CommandRoute(val noteId: Long = 0, val listen: Boolean = false)
@Serializable data object RemindersRoute
@Serializable data object TrashRoute
@Serializable data object SettingsRoute
@Serializable data object PrivacyRoute

@Composable
fun AppNavigation(
    launchAction: LaunchAction?,
    isLocked: Boolean,
    onLaunchActionHandled: () -> Unit,
    viewModel: LaunchViewModel = hiltViewModel(),
) {
    val navigation = rememberNavController()
    LaunchedEffect(launchAction) {
        val action = launchAction ?: return@LaunchedEffect
        onLaunchActionHandled()
        val route = viewModel.routeFor(action)
        // Kayıt ekranından geri dönünce not açık kalsın (boşsa düzenleyici onu temizler).
        if (route is RecorderRoute) navigation.navigate(EditorRoute(route.noteId))
        navigation.navigate(route)
    }
    // Kilitliyken ekran okuyucu da alttaki notları okuyamamalı.
    val modifier = if (isLocked) Modifier.clearAndSetSemantics {} else Modifier
    NavHost(navigation, startDestination = HomeRoute(), modifier = modifier) {
        composable<HomeRoute> {
            HomeScreen(
                onOpenNote = { navigation.navigate(EditorRoute(it)) },
                onRecord = { navigation.navigate(EditorRoute(it)); navigation.navigate(RecorderRoute(it)) },
                onCommand = { listen -> navigation.navigate(CommandRoute(listen = listen)) },
                onReminders = { navigation.navigate(RemindersRoute) },
                onTrash = { navigation.navigate(TrashRoute) },
                onSettings = { navigation.navigate(SettingsRoute) },
            )
        }
        composable<EditorRoute> {
            EditorScreen(
                onBack = navigation.backAction(),
                onOpenNote = { navigation.navigate(EditorRoute(it)) },
                onRecord = { navigation.navigate(RecorderRoute(it)) },
                onDraw = { navigation.navigate(DrawingRoute(it)) },
                onTranscript = { navigation.navigate(TranscriptRoute(it)) },
                onCommand = { navigation.navigate(CommandRoute(noteId = it)) },
                onSettings = { navigation.navigate(SettingsRoute) },
            )
        }
        composable<RecorderRoute> {
            RecorderScreen(
                onBack = navigation.backAction(),
                onFinished = { attachmentId ->
                    navigation.popBackStack()
                    navigation.navigate(TranscriptRoute(attachmentId))
                },
            )
        }
        composable<TranscriptRoute> { TranscriptScreen(onBack = navigation.backAction()) }
        composable<DrawingRoute> { DrawingScreen(onBack = navigation.backAction()) }
        composable<CommandRoute> {
            CommandScreen(
                onBack = navigation.backAction(),
                onOpenNote = { navigation.navigate(EditorRoute(it)) },
                onSearch = { query ->
                    navigation.navigate(HomeRoute(query)) { popUpTo<HomeRoute> { inclusive = true } }
                },
            )
        }
        composable<RemindersRoute> {
            RemindersScreen(onBack = navigation.backAction(), onOpenNote = { navigation.navigate(EditorRoute(it)) })
        }
        composable<TrashRoute> { TrashScreen(onBack = navigation.backAction()) }
        composable<SettingsRoute> {
            SettingsScreen(onBack = navigation.backAction(), onPrivacy = { navigation.navigate(PrivacyRoute) })
        }
        composable<PrivacyRoute> { PrivacyScreen(onBack = navigation.backAction()) }
    }
}

/** Geçiş sürerken ikinci kez basılan "geri" bir ekran fazla kapatmasın. */
@Composable
private fun NavHostController.backAction(): () -> Unit = dropUnlessResumed { popBackStack() }
