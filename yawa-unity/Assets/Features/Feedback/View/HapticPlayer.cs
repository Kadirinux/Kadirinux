using UnityEngine;
using Yawa.Core.Settings;
using Yawa.Feedback.Core;

namespace Yawa.Feedback
{
    /// <summary>
    /// Android'in hazır dokunma titreşimlerini çağırır. <c>Handheld.Vibrate</c> kullanılmaz: yarım saniyelik
    /// tek bir uğultudur ve titreşim izni ister. Hazır efektler telefonun kendi titreşim ayarına da uyar.
    /// </summary>
    internal sealed class HapticPlayer
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // android.view.HapticFeedbackConstants değerleri.
        private const int LongPress = 0;
        private const int VirtualKey = 1;
        private const int ContextClick = 6;
        private const int Confirm = 16;
        private const int Reject = 17;
        private const int FirstApiWithConfirm = 30;

        private readonly AndroidJavaObject? activity;
        private readonly bool hasConfirm;

        public HapticPlayer()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                hasConfirm = version.GetStatic<int>("SDK_INT") >= FirstApiWithConfirm;
            }
            catch (AndroidJavaException exception)
            {
                // Titreşim olmadan da oyun eksiksiz oynanır.
                Debug.LogWarning($"Titreşim kullanılamıyor: {exception.Message}");
            }
        }

        public void Play(HapticCue cue)
        {
            if (activity == null || !GamePreferences.IsVibrationOn)
            {
                return;
            }

            int effect = GetEffect(cue);

            // Görünüm yalnızca Android'in arayüz iş parçacığından kullanılabilir.
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow");
                using AndroidJavaObject view = window.Call<AndroidJavaObject>("getDecorView");
                view.Call<bool>("performHapticFeedback", effect);
            }));
        }

        private int GetEffect(HapticCue cue) => cue switch
        {
            HapticCue.Tick => VirtualKey,
            HapticCue.Confirm => hasConfirm ? Confirm : ContextClick,
            HapticCue.Reject => hasConfirm ? Reject : LongPress,
            _ => LongPress,
        };
#else
        public void Play(HapticCue cue)
        {
        }
#endif
    }
}
