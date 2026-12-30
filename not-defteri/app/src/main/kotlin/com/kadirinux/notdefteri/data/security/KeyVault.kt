package com.kadirinux.notdefteri.data.security

import android.content.Context
import android.security.keystore.KeyGenParameterSpec
import android.security.keystore.KeyProperties
import android.util.Base64
import androidx.core.content.edit
import dagger.hilt.android.qualifiers.ApplicationContext
import java.security.KeyStore
import java.security.SecureRandom
import javax.crypto.Cipher
import javax.crypto.KeyGenerator
import javax.crypto.SecretKey
import javax.crypto.spec.GCMParameterSpec
import javax.crypto.spec.SecretKeySpec
import javax.inject.Inject
import javax.inject.Singleton

/** Anahtarları kullanıma sunar; testlerde sahte uygulamayla değiştirilebilir. */
interface KeyProvider {
    fun key(purpose: Purpose): SecretKey

    enum class Purpose { DATABASE, FILES, LOCKED_NOTES }
}

/**
 * Her amaç için rastgele bir AES-256 anahtarı üretir ve onu Android Keystore'daki, cihazdan çıkarılamayan
 * anahtarla sarar. Büyük veriyi doğrudan Keystore ile şifrelemek çok yavaş olduğu için bu iki katman gerekir.
 */
@Singleton
class KeyVault @Inject constructor(@param:ApplicationContext private val context: Context) : KeyProvider {
    private val preferences = context.getSharedPreferences("wrapped_keys", Context.MODE_PRIVATE)
    private val cache = mutableMapOf<KeyProvider.Purpose, SecretKey>()

    @Synchronized
    override fun key(purpose: KeyProvider.Purpose): SecretKey = cache.getOrPut(purpose) {
        val stored = preferences.getString(purpose.name, null)
        SecretKeySpec(if (stored == null) createAndStore(purpose) else unwrap(stored), "AES")
    }

    private fun createAndStore(purpose: KeyProvider.Purpose): ByteArray {
        val rawKey = ByteArray(KEY_BYTES).also(SecureRandom()::nextBytes)
        val cipher = Cipher.getInstance(TRANSFORMATION).apply { init(Cipher.ENCRYPT_MODE, wrappingKey()) }
        val wrapped = cipher.iv + cipher.doFinal(rawKey)
        // commit: anahtar diske yazılmadan onunla veri şifrelenirse, ani kapanmada veri kaybolur.
        preferences.edit(commit = true) { putString(purpose.name, Base64.encodeToString(wrapped, Base64.NO_WRAP)) }
        return rawKey
    }

    private fun unwrap(stored: String): ByteArray {
        val wrapped = Base64.decode(stored, Base64.NO_WRAP)
        return Cipher.getInstance(TRANSFORMATION).run {
            init(Cipher.DECRYPT_MODE, wrappingKey(), GCMParameterSpec(TAG_BITS, wrapped, 0, IV_BYTES))
            doFinal(wrapped, IV_BYTES, wrapped.size - IV_BYTES)
        }
    }

    private fun wrappingKey(): SecretKey {
        val keyStore = KeyStore.getInstance(PROVIDER).apply { load(null) }
        (keyStore.getKey(ALIAS, null) as? SecretKey)?.let { return it }
        val spec = KeyGenParameterSpec.Builder(ALIAS, KeyProperties.PURPOSE_ENCRYPT or KeyProperties.PURPOSE_DECRYPT)
            .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
            .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
            .setKeySize(KEY_BYTES * 8)
            .build()
        return KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, PROVIDER).apply { init(spec) }.generateKey()
    }

    private companion object {
        const val PROVIDER = "AndroidKeyStore"
        const val ALIAS = "notdefteri_wrapping_key"
        const val TRANSFORMATION = "AES/GCM/NoPadding"
        const val KEY_BYTES = 32
        const val IV_BYTES = 12
        const val TAG_BITS = 128
    }
}
