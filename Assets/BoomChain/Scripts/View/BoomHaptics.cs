using System;
using UnityEngine;

namespace BoomChain.View
{
    /// <summary>
    /// Haptic feedback seam: Android Vibrator through JNI (needs the VIBRATE permission declared in
    /// Assets/Plugins/Android/AndroidManifest.xml), Handheld.Vibrate on iOS, silent on desktop and
    /// in batch mode. All calls are guarded so a missing device service can never break gameplay.
    /// </summary>
    public static class BoomHaptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static bool _resolved;
#endif

        public static void Vibrate(int milliseconds, bool enabled)
        {
            if (!enabled || milliseconds <= 0 || Application.isBatchMode) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!_resolved)
                {
                    _resolved = true;
                    using (AndroidJavaClass unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        int sdk = 0;
                        try
                        {
                            using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                            {
                                sdk = version.GetStatic<int>("SDK_INT");
                            }
                        }
                        catch (Exception) { }
                        if (sdk >= 31)
                        {
                            try
                            {
                                using (AndroidJavaObject manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                                {
                                    if (manager != null) _vibrator = manager.Call<AndroidJavaObject>("getDefaultVibrator");
                                }
                            }
                            catch (Exception) { _vibrator = null; }
                        }
                        if (_vibrator == null)
                        {
                            _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                        }
                    }
                }
                if (_vibrator != null) _vibrator.Call("vibrate", (long)milliseconds);
            }
            catch (Exception) { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { Handheld.Vibrate(); } catch (Exception) { }
#endif
        }
    }
}
