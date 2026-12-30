package com.kadirinux.notdefteri.core.security

import java.io.IOException
import java.io.InputStream
import java.io.OutputStream
import java.security.MessageDigest
import java.security.SecureRandom
import javax.crypto.SecretKey
import javax.crypto.SecretKeyFactory
import javax.crypto.spec.PBEKeySpec
import javax.crypto.spec.SecretKeySpec

internal object KeyDerivation {
    const val SALT_SIZE = 16

    fun newSalt(): ByteArray = ByteArray(SALT_SIZE).also(SecureRandom()::nextBytes)

    fun derive(secret: CharArray, salt: ByteArray, iterations: Int): ByteArray {
        val spec = PBEKeySpec(secret, salt, iterations, 256)
        return try {
            SecretKeyFactory.getInstance("PBKDF2WithHmacSHA256").generateSecret(spec).encoded
        } finally {
            spec.clearPassword()
        }
    }
}

/** PIN'in kendisi saklanmaz; yalnızca tuzlanmış ve yavaşlatılmış özeti tutulur. */
data class PinHash(val salt: ByteArray, val hash: ByteArray) {
    fun matches(pin: String): Boolean =
        MessageDigest.isEqual(hash, KeyDerivation.derive(pin.toCharArray(), salt, ITERATIONS))

    override fun equals(other: Any?): Boolean =
        other is PinHash && salt.contentEquals(other.salt) && hash.contentEquals(other.hash)

    override fun hashCode(): Int = 31 * salt.contentHashCode() + hash.contentHashCode()

    companion object {
        private const val ITERATIONS = 150_000

        fun create(pin: String): PinHash {
            require(PinPolicy.isValid(pin)) { "PIN 4-8 rakam olmalı" }
            val salt = KeyDerivation.newSalt()
            return PinHash(salt, KeyDerivation.derive(pin.toCharArray(), salt, ITERATIONS))
        }
    }
}

object PinPolicy {
    const val MIN_LENGTH = 4
    const val MAX_LENGTH = 8
    private const val FREE_ATTEMPTS = 5
    private const val BASE_DELAY_MS = 30_000L
    private const val MAX_DOUBLINGS = 7

    fun isValid(pin: String): Boolean = pin.length in MIN_LENGTH..MAX_LENGTH && pin.all { it in '0'..'9' }

    /** Beşinci hatadan sonra bekleme 30 sn'den başlar ve her hatada ikiye katlanır. */
    fun lockoutMs(failedAttempts: Int): Long {
        if (failedAttempts < FREE_ATTEMPTS) return 0
        return BASE_DELAY_MS shl (failedAttempts - FREE_ATTEMPTS).coerceAtMost(MAX_DOUBLINGS)
    }
}

/** Parola korumalı yedek dosyası. Anahtar yalnızca kullanıcının parolasından türetilir. */
object BackupCrypto {
    private val MAGIC = "NDBACKUP1".toByteArray()
    private const val ITERATIONS = 310_000
    const val MIN_PASSWORD_LENGTH = 8

    fun encryptingStream(output: OutputStream, password: String): OutputStream {
        require(password.length >= MIN_PASSWORD_LENGTH) { "Yedek parolası en az $MIN_PASSWORD_LENGTH karakter olmalı" }
        val salt = KeyDerivation.newSalt()
        output.write(MAGIC)
        output.write(salt)
        return ChunkedCipher.encryptingStream(output, key(password, salt))
    }

    /** Yanlış parolada okuma sırasında [javax.crypto.AEADBadTagException] oluşur. */
    fun decryptingStream(input: InputStream, password: String): InputStream {
        val magic = input.readFully(MAGIC.size)
        if (!magic.contentEquals(MAGIC)) throw IOException("Bu dosya bir Not Defteri yedeği değil")
        return ChunkedCipher.decryptingStream(input, key(password, input.readFully(KeyDerivation.SALT_SIZE)))
    }

    private fun key(password: String, salt: ByteArray): SecretKey =
        SecretKeySpec(KeyDerivation.derive(password.toCharArray(), salt, ITERATIONS), "AES")

    private fun InputStream.readFully(size: Int): ByteArray {
        val result = ByteArray(size)
        var filled = 0
        while (filled < size) {
            val count = read(result, filled, size - filled)
            if (count < 0) throw IOException("Yedek dosyası eksik")
            filled += count
        }
        return result
    }
}
