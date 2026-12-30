package com.kadirinux.notdefteri.core.security

import org.junit.Assert.assertArrayEquals
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertThrows
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.rules.TemporaryFolder
import java.io.ByteArrayOutputStream
import java.io.IOException
import javax.crypto.AEADBadTagException
import javax.crypto.spec.SecretKeySpec
import kotlin.random.Random

class SecurityTest {
    @get:Rule val folder = TemporaryFolder()
    private val key = SecretKeySpec(ByteArray(32) { it.toByte() }, "AES")

    private fun encrypt(data: ByteArray): ByteArray =
        ByteArrayOutputStream().also { out -> ChunkedCipher.encryptingStream(out, key).use { it.write(data) } }.toByteArray()

    @Test fun should_roundTrip_when_sizesCrossChunkBoundaries() {
        for (size in listOf(0, 1, 65_535, 65_536, 65_537, 200_000)) {
            val data = Random(size).nextBytes(size)
            assertArrayEquals(data, ChunkedCipher.decryptingStream(encrypt(data).inputStream(), key).readBytes())
        }
    }

    @Test fun should_readRandomPositions_when_fileIsEncrypted() {
        val data = Random(1).nextBytes(150_000)
        val file = folder.newFile().apply { writeBytes(encrypt(data)) }
        EncryptedFileReader(file, key).use { reader ->
            assertEquals(150_000L, reader.length)
            val buffer = ByteArray(1_000)
            assertEquals(1_000, reader.readAt(65_000, buffer, 0, 1_000))
            assertArrayEquals(data.copyOfRange(65_000, 66_000), buffer)
            assertEquals(10, reader.readAt(149_990, buffer, 0, 1_000))
            assertEquals(-1, reader.readAt(150_000, buffer, 0, 10))
        }
    }

    @Test fun should_failToDecrypt_when_fileIsTampered() {
        val encrypted = encrypt(ByteArray(100)).also { it[60] = (it[60] + 1).toByte() }
        assertThrows(AEADBadTagException::class.java) {
            ChunkedCipher.decryptingStream(encrypted.inputStream(), key).readBytes()
        }
    }

    @Test fun should_openBackup_only_when_passwordIsCorrect() {
        val out = ByteArrayOutputStream()
        BackupCrypto.encryptingStream(out, "dogru-parola").use { it.write("gizli".toByteArray()) }
        val bytes = out.toByteArray()
        assertEquals("gizli", BackupCrypto.decryptingStream(bytes.inputStream(), "dogru-parola").readBytes().decodeToString())
        assertThrows(AEADBadTagException::class.java) {
            BackupCrypto.decryptingStream(bytes.inputStream(), "yanlis-parola").readBytes()
        }
        assertThrows(IOException::class.java) { BackupCrypto.decryptingStream("rastgele dosya".byteInputStream(), "x") }
    }

    @Test fun should_verifyPinAndSlowDownGuessing() {
        val hash = PinHash.create("1234")
        assertTrue(hash.matches("1234"))
        assertFalse(hash.matches("1235"))
        assertFalse(PinPolicy.isValid("12a4"))
        assertEquals(0, PinPolicy.lockoutMs(4))
        assertEquals(30_000, PinPolicy.lockoutMs(5))
        assertEquals(60_000, PinPolicy.lockoutMs(6))
    }
}
