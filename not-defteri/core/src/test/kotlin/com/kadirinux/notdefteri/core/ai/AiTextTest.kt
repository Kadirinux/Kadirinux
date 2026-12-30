package com.kadirinux.notdefteri.core.ai

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class AiTextTest {
    private val article = "Proje bütçesi bu yıl artırıldı. Hava dün oldukça güzeldi ve yürüdük. " +
        "Proje ekibi bütçe raporunu müşteriye sundu. Müşteri proje raporunu onayladı. Kedim çok uyuyor bugünlerde."

    @Test fun should_pickInformativeSentences_when_summarizing() {
        val summary = Summarizer.summarize(article)
        assertTrue(summary.isNotEmpty() && summary.all { it in article })
        assertTrue(summary.none { it.startsWith("Kedim") || it.startsWith("Hava") })
    }

    @Test fun should_returnEmpty_when_textIsShort() = assertTrue(Summarizer.summarize("Kısa bir not.").isEmpty())

    @Test fun should_suggestLocalizedCategories() {
        assertTrue("alışveriş" in AutoTagger.suggest("", "marketten süt ve ekmek al", "tr"))
        assertTrue("shopping" in AutoTagger.suggest("", "buy milk and bread at the grocery", "en"))
        assertEquals(emptyList<String>(), AutoTagger.suggest("", "marketten süt", "tr", existing = setOf("Alışveriş")))
    }

    @Test fun should_suggestFrequentWords() =
        assertTrue("fotosentez" in AutoTagger.suggest("", "fotosentez nedir, fotosentezin evreleri, fotosentezde ışık", "tr"))
}
