using UnityEngine;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Short vibration pulses for the punchiest moments (bombs, lines, wins). On Android a pulse of a few
    /// milliseconds goes through the system Vibrator; elsewhere on mobile Handheld.Vibrate is used for the
    /// strongest events only (it cannot be shortened). Does nothing in the editor and on desktop.
    /// </summary>
    public static class Haptics
    {
        static float lastPulse;

        public static void For(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Invalid: Pulse(30); break;
                case Sfx.Line: Pulse(25); break;
                case Sfx.Bomb: Pulse(45); break;
                case Sfx.Orb: Pulse(60); break;
                case Sfx.Booster: Pulse(30); break;
                case Sfx.Win: Pulse(120, true); break;
                case Sfx.Lose: Pulse(90, true); break;
            }
        }

        public static void Pulse(long ms, bool strong = false)
        {
            // Cascades fire many effects in a row: keep pulses apart so the phone does not buzz constantly.
            if (Time.unscaledTime - lastPulse < 0.08f) return;
            lastPulse = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (vibrator == null)
                {
                    using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (vibrator != null) { vibrator.Call("vibrate", ms); return; }
            }
            catch (System.Exception) { vibrator = null; }
            if (strong) Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            if (strong) Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;

        // Referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the Android manifest.
        static void KeepPermission() { Handheld.Vibrate(); }
#endif
    }
}
