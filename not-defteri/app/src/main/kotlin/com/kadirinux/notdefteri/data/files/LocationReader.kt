package com.kadirinux.notdefteri.data.files

import android.annotation.SuppressLint
import android.content.Context
import android.location.Location
import android.location.LocationManager
import androidx.core.content.ContextCompat
import androidx.core.content.getSystemService
import androidx.core.location.LocationManagerCompat
import com.kadirinux.notdefteri.domain.model.GeoPoint
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.withTimeoutOrNull
import javax.inject.Inject
import kotlin.coroutines.resume

/**
 * Konumu cihazın kendi sağlayıcısından okur. Google Play Services ve adres çözümleme (Geocoder)
 * kullanılmaz; ikisi de konumu sunucuya gönderebilir. Notta yalnızca koordinat saklanır.
 */
class LocationReader @Inject constructor(@param:ApplicationContext private val context: Context) {
    @SuppressLint("MissingPermission")
    suspend fun current(): GeoPoint? {
        val manager = context.getSystemService<LocationManager>() ?: return null
        val provider = listOf(LocationManager.GPS_PROVIDER, LocationManager.NETWORK_PROVIDER)
            .filter { manager.allProviders.contains(it) && manager.isProviderEnabled(it) }
        for (name in provider.reversed()) {
            val location = try {
                withTimeoutOrNull(TIMEOUT_MS) {
                    suspendCancellableCoroutine<Location?> { continuation ->
                        val signal = android.os.CancellationSignal()
                        continuation.invokeOnCancellation { signal.cancel() }
                        LocationManagerCompat.getCurrentLocation(
                            manager,
                            name,
                            signal,
                            ContextCompat.getMainExecutor(context),
                        ) { continuation.resume(it) }
                    }
                }
            } catch (_: SecurityException) {
                null // Kullanıcı yalnızca yaklaşık konuma izin verdiyse GPS sağlayıcısı reddedebilir.
            }
            if (location != null) return GeoPoint(location.latitude, location.longitude)
        }
        return null
    }

    private companion object {
        const val TIMEOUT_MS = 15_000L
    }
}
