package com.kadirinux.notdefteri

import android.graphics.Bitmap
import androidx.compose.ui.test.ExperimentalTestApi
import androidx.compose.ui.test.hasTestTag
import androidx.compose.ui.test.hasText
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onFirst
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performScrollTo
import androidx.compose.ui.test.performTextInput
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import com.kadirinux.notdefteri.data.settings.SpeechLanguage
import com.kadirinux.notdefteri.speech.SpeechModels
import kotlinx.coroutines.runBlocking
import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.FixMethodOrder
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import org.junit.runners.MethodSorters
import org.vosk.Recognizer
import java.io.File

/** Gerçek cihazda (şifreli veritabanı, Keystore, gezinme) ana akışları baştan sona dener. */
@OptIn(ExperimentalTestApi::class)
@RunWith(AndroidJUnit4::class)
@FixMethodOrder(MethodSorters.NAME_ASCENDING)
class AppFlowTest {
    @get:Rule val rule = createAndroidComposeRule<MainActivity>()

    private fun text(id: Int): String = rule.activity.getString(id)
    private fun waitFor(tag: String) = rule.waitUntilAtLeastOneExists(hasTestTag(tag), TIMEOUT_MS)
    private fun waitForText(value: String) = rule.waitUntilAtLeastOneExists(hasText(value, substring = true), TIMEOUT_MS)
    private fun goBack() = rule.runOnUiThread { rule.activity.onBackPressedDispatcher.onBackPressed() }

    /** CI bu görüntüleri README için cihazdan çeker. */
    private fun capture(name: String) {
        rule.waitForIdle()
        val folder = File(rule.activity.getExternalFilesDir(null), "screenshots").apply { mkdirs() }
        InstrumentationRegistry.getInstrumentation().uiAutomation.takeScreenshot()?.let { image ->
            File(folder, "$name.png").outputStream().use { image.compress(Bitmap.CompressFormat.PNG, 100, it) }
        }
    }

    private fun createNote(title: String, body: String) {
        waitFor("new_note")
        rule.onNodeWithTag("new_note").performClick()
        waitFor("body")
        rule.onNodeWithTag("title").performTextInput(title)
        rule.onNodeWithTag("body").performTextInput(body)
    }

    @Test fun a_should_suggestReminder_andKeepNoteAfterLeaving() {
        createNote("Diş hekimi", "Yarın 16:00'da randevum var. Muayene kartını yanıma almalıyım.")
        waitFor("suggestion")
        capture("2-duzenleyici")
        goBack()
        waitForText("Diş hekimi")
    }

    @Test fun b_should_findNoteBySearch() {
        createNote("Alışveriş", "süt, ekmek ve peynir")
        goBack()
        waitForText("Alışveriş")
        capture("1-notlar")
        rule.onNodeWithTag("search").performTextInput("PEYNİR")
        rule.waitUntilDoesNotExist(hasText("Diş hekimi"), TIMEOUT_MS)
        waitForText("Alışveriş")
    }

    @Test fun c_should_runCommand_afterConfirmation() {
        waitFor("command")
        rule.onNodeWithTag("command").performClick()
        waitFor("command_input")
        rule.onNodeWithTag("command_input").performTextInput("alışveriş notuna yumurta ekle")
        rule.onNodeWithTag("run_command").performClick()
        waitFor("confirm_command")
        capture("3-komut")
        rule.onAllNodesWithTag("confirm_command").onFirst().performClick()
        waitFor("command_result")
        goBack()
        waitForText("yumurta")
    }

    @Test fun d_should_openEveryMenuScreen() {
        val screens = listOf(R.string.reminders to null, R.string.trash to null, R.string.settings to "4-ayarlar")
        for ((title, image) in screens) {
            waitFor("menu")
            rule.onNodeWithTag("menu").performClick()
            waitForText(text(title))
            rule.onNodeWithText(text(title)).performClick()
            rule.waitUntilDoesNotExist(hasTestTag("menu"), TIMEOUT_MS)
            waitForText(text(title))
            image?.let(::capture)
            if (title == R.string.settings) {
                rule.onNodeWithText(text(R.string.privacy_panel)).performScrollTo().performClick()
                waitForText(text(R.string.privacy_headline))
                capture("5-gizlilik")
                goBack()
                waitForText(text(R.string.privacy_panel))
            }
            goBack()
        }
        waitFor("new_note")
    }

    @Test fun e_should_loadSpeechModels_andStaySilentOnSilence() = runBlocking<Unit> {
        val models = SpeechModels(rule.activity, rule.activity.settingsRepository)
        for (language in SpeechLanguage.entries) {
            val silence = ShortArray(SAMPLE_RATE)
            Recognizer(models.load(language), SAMPLE_RATE.toFloat()).use { recognizer ->
                recognizer.acceptWaveForm(silence, silence.size)
                assertEquals(language.name, "", JSONObject(recognizer.finalResult).getString("text"))
            }
        }
    }

    private companion object {
        const val TIMEOUT_MS = 20_000L
        const val SAMPLE_RATE = 16_000
    }
}
