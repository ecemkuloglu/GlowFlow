using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GlowFlow.Game
{
    /// <summary>
    /// Hafif dokunsal geri bildirim.
    ///  - iOS: Plugins/iOS/GlowFlowHaptics.mm → UIImpactFeedbackGenerator / UINotificationFeedbackGenerator
    ///  - Android 8+: Vibrator + VibrationEffect (kısa, ayarlı şiddet); eski sürümde kısa titreşim
    ///  - Editor / masaüstü: hiçbir şey yapmaz
    /// Handheld.Vibrate kullanılmaz (çok uzun ve sert); sadece Android'de VIBRATE izninin eklenmesi için referans var.
    /// Ayarlar menüsünden kapatılabilir (Haptics.Enabled).
    /// </summary>
    public static class Haptics
    {
        public enum Kind { Light = 0, Medium = 1, Heavy = 2, Success = 3, Warning = 4, Error = 5 }

        private const string Key = "gf_haptics";
        private static float _lastLight;

        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt(Key, 1) == 1; }
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Art arda gelen hafif titreşimleri seyreltir (isabet yağmurunda telefon "vızıldamasın").</summary>
        public static void LightThrottled()
        {
            if (Time.unscaledTime - _lastLight < 0.06f) return;
            _lastLight = Time.unscaledTime;
            Play(Kind.Light);
        }

        public static void Play(Kind kind)
        {
            if (!Enabled) return;
#if UNITY_IOS && !UNITY_EDITOR
            GlowFlowHaptic((int)kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
            Android.Play(kind);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void GlowFlowHaptic(int kind);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private static class Android
        {
            private static AndroidJavaObject _vibrator;
            private static int _sdk = -1;

            public static void Play(Kind kind)
            {
                try
                {
                    if (_sdk < 0) Init();
                    if (_vibrator == null) return;
                    long ms; int amplitude;
                    switch (kind)
                    {
                        case Kind.Light: ms = 12; amplitude = 60; break;
                        case Kind.Medium: ms = 20; amplitude = 120; break;
                        case Kind.Heavy: ms = 30; amplitude = 200; break;
                        case Kind.Success: ms = 40; amplitude = 140; break;
                        case Kind.Warning: ms = 50; amplitude = 170; break;
                        default: ms = 70; amplitude = 220; break;
                    }
                    if (_sdk >= 26)
                    {
                        using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var e = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
                            _vibrator.Call("vibrate", e);
                    }
                    else
                    {
                        _vibrator.Call("vibrate", ms);
                    }
                }
                catch (System.Exception)
                {
                    _vibrator = null; // cihaz desteklemiyorsa sessizce kapat
                }
            }

            private static void Init()
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    _sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
        }

        // Bu satır hiç çalışmaz; Unity'nin Android manifest'ine VIBRATE iznini eklemesi için gerekli.
        private static void RequestVibratePermission() { Handheld.Vibrate(); }
#endif
    }
}
