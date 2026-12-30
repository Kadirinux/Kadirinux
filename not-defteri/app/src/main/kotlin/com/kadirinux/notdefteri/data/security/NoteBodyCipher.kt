package com.kadirinux.notdefteri.data.security

import com.kadirinux.notdefteri.core.text.RichText
import kotlinx.serialization.json.Json
import java.util.Base64
import javax.crypto.Cipher
import javax.crypto.spec.GCMParameterSpec
import javax.inject.Inject
import javax.inject.Singleton

/** Not gövdesini veritabanı sütununa çevirir; kilitli notlarda ikinci bir şifreleme katmanı ekler. */
@Singleton
class NoteBodyCipher @Inject constructor(private val keys: KeyProvider) {
    fun encode(body: RichText, isLocked: Boolean): String {
        val json = Json.encodeToString(RichText.serializer(), body)
        if (!isLocked) return json
        val cipher = Cipher.getInstance(TRANSFORMATION).apply {
            init(Cipher.ENCRYPT_MODE, keys.key(KeyProvider.Purpose.LOCKED_NOTES))
        }
        return Base64.getEncoder().encodeToString(cipher.iv + cipher.doFinal(json.toByteArray()))
    }

    fun decode(stored: String, isLocked: Boolean): RichText {
        val json = if (isLocked) decrypt(Base64.getDecoder().decode(stored)) else stored
        return Json.decodeFromString(RichText.serializer(), json)
    }

    private fun decrypt(data: ByteArray): String = Cipher.getInstance(TRANSFORMATION).run {
        init(Cipher.DECRYPT_MODE, keys.key(KeyProvider.Purpose.LOCKED_NOTES), GCMParameterSpec(128, data, 0, IV_BYTES))
        doFinal(data, IV_BYTES, data.size - IV_BYTES).decodeToString()
    }

    private companion object {
        const val TRANSFORMATION = "AES/GCM/NoPadding"
        const val IV_BYTES = 12
    }
}
