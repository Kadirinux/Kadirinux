using UnityEngine;

namespace Yawa.Feedback
{
    /// <summary>Telefonun "Animasyonları kaldır" erişilebilirlik ayarı.</summary>
    public static class SystemMotion
    {
        public static bool IsReduced()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                using var settings = new AndroidJavaClass("android.provider.Settings$Global");
                return settings.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f) == 0f;
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning($"Animasyon ayarı okunamadı: {exception.Message}");
                return false;
            }
#else
            return false;
#endif
        }
    }
}
