package com.kadirinux.notdefteri.domain

/**
 * İleri sürümdeki isteğe bağlı bulut senkronizasyonunun sınırı. MVP'de uygulaması yoktur ve internet izni
 * istenmediği için çalışması da mümkün değildir.
 *
 * TODO(ileri sürüm): uçtan uca şifreli uygulama, çakışma çözümü ve sürüm geçmişi.
 */
interface SyncProvider {
    /** Yalnızca istemcide şifrelenmiş veri kabul eder; sunucu düz metni asla görmez. */
    suspend fun push(encryptedChanges: ByteArray)
    suspend fun pull(sinceRevision: Long): List<ByteArray>
}

object FeatureFlags {
    const val CLOUD_SYNC = false
}
