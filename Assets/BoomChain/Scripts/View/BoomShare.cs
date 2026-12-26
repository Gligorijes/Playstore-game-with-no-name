using System;
using UnityEngine;

namespace BoomChain.View
{
    /// <summary>
    /// Cross-platform share seam. Android opens the native share sheet ("Share Chainoku") through
    /// the UnityPlayer activity; every other platform copies the message to the clipboard.
    /// If the JNI bridge ever fails the app falls back to clipboard copying as well.
    /// </summary>
    public static class BoomShare
    {
        /// <summary>Shares or copies `text`. Returns true on Android when the share sheet launched, false when it was only copied.</summary>
        public static bool Share(string text, string chooserTitle = "Share Chainoku")
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (Application.isBatchMode) return false; // never touch the real clipboard in automated test runs
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                using (AndroidJavaObject send = new AndroidJavaObject("android.content.Intent", intentClass.GetStatic<AndroidJavaObject>("ACTION_SEND")))
                {
                    send.Call<AndroidJavaObject>("setType", "text/plain");
                    send.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<AndroidJavaObject>("EXTRA_TEXT"), text);
                    using (AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", send, chooserTitle))
                    {
                        activity.Call("startActivity", chooser);
                    }
                }
                return true;
            }
            catch (Exception)
            {
                // fall through to the clipboard
            }
#endif
            CopyToClipboard(text);
            return false;
        }

        public static void CopyToClipboard(string text)
        {
            try { GUIUtility.systemCopyBuffer = text ?? string.Empty; } catch { }
        }
    }
}
